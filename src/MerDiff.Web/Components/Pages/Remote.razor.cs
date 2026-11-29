using MerDiff.Sources;
using MerDiff.Sources.Git;
using MerDiff.Sources.Remote;
using MerDiff.Web.Services;
using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Pages;

/// <summary>
/// The Remote Repo page. After connecting to a GitHub or Azure DevOps repository, the user either
/// picks a file and two of its revisions, or opens a pull request and picks one of its changed
/// diagram files. Pasting a pull request link opens it directly.
/// </summary>
public sealed partial class Remote
{
    private const int HistoryLimit = 50;

    private string? _input;
    private string? _token;
    private IRemoteSource? _source;
    private RemoteRepository? _repository;
    private bool _busy;
    private bool _pullRequestMode;
    private string? _error;

    // One file mode
    private IReadOnlyList<Revision> _refs = [];
    private IReadOnlyList<string> _files = [];
    private bool _filesTruncated;
    private string? _selectedFile;
    private IReadOnlyList<Revision> _fileRevisions = [];
    private Revision? _fileOld;
    private Revision? _fileNew;

    // Pull request mode
    private string? _pullRequestInput;
    private PullRequest? _pullRequest;
    private DiagramFileChange? _selectedChange;

    // The comparison
    private DiagramDocument? _oldDocument;
    private DiagramDocument? _newDocument;
    private readonly List<string> _notes = [];
    private int _loadVersion;
    private string? _oldSourceLabel;
    private string? _newSourceLabel;

    /// <summary>Creates GitHub and Azure DevOps sources.</summary>
    [Inject]
    public required RemoteSourceFactory Sources { get; set; }

    /// <summary>Tokens remembered in memory for this browser session.</summary>
    [Inject]
    public required RemoteCredentials Credentials { get; set; }

    private async Task ConnectAsync()
    {
        _error = null;
        if (!RemoteLocationParser.TryParse(_input ?? "", out var location, out var parseError))
        {
            _error = parseError;
            return;
        }

        if (!string.IsNullOrWhiteSpace(_token))
        {
            Credentials.Set(location, _token);
        }

        _token = null; // don't keep the token in the form field once it's stored
        var source = Sources.Create(location, Credentials.Get(location));

        _busy = true;
        try
        {
            if (location.PullRequest is { } number)
            {
                _source = source;
                _pullRequestMode = true;
                _pullRequestInput = number.ToString();
                await LoadPullRequestAsync(number);

                // The file list is optional in pull request mode; load it quietly for the One file tab.
                await TryLoadRepositoryAsync();
                return;
            }

            _repository = await source.GetRepositoryAsync();
            _source = source;
            await LoadRepositoryAsync();
            if (location.Path is { } path && _files.Contains(path))
            {
                await SelectFileAsync(path);
            }
        }
        catch (RemoteSourceException ex)
        {
            _error = ex.Message;
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task TryLoadRepositoryAsync()
    {
        try
        {
            _repository = await _source!.GetRepositoryAsync();
            await LoadRepositoryAsync();
        }
        catch (RemoteSourceException)
        {
            _repository = null; // the pull request still works without the repository listing
        }
    }

    private async Task LoadRepositoryAsync()
    {
        _refs = await _source!.ListRevisionsAsync();
        var head = _refs.First(r => r.Kind == RevisionKind.Head);
        var files = await _source.ListDiagramFilesAsync(head);
        _files = files.Paths;
        _filesTruncated = files.Truncated;
    }

    private void Disconnect()
    {
        if (_source is not null)
        {
            Credentials.Set(_source.Location, null);
        }

        _source = null;
        _repository = null;
        _refs = [];
        _files = [];
        _filesTruncated = false;
        _selectedFile = null;
        _fileRevisions = [];
        _fileOld = _fileNew = null;
        _pullRequest = null;
        _pullRequestInput = null;
        _selectedChange = null;
        _pullRequestMode = false;
        _error = null;
        ClearComparison();
    }

    private void ClearComparison()
    {
        _loadVersion++;
        _oldDocument = _newDocument = null;
        _notes.Clear();
    }

    private void SetMode(bool pullRequest)
    {
        if (_pullRequestMode != pullRequest)
        {
            _pullRequestMode = pullRequest;
            _error = null;
            ClearComparison();
        }
    }

    private async Task SelectFileAsync(string path)
    {
        if (_source is null)
        {
            return;
        }

        _selectedFile = path;
        _error = null;
        ClearComparison();
        var head = _refs.First(r => r.Kind == RevisionKind.Head);
        IReadOnlyList<Revision> history;
        try
        {
            history = await _source.ListFileHistoryAsync(path, head, HistoryLimit);
        }
        catch (RemoteSourceException ex)
        {
            history = [];
            _error = ex.Message;
        }

        _fileRevisions = [.. _refs, .. history];

        // Default: the file's previous change against the default branch, i.e. "what changed last".
        _fileOld = history.Count > 1 ? history[1] : head;
        _fileNew = head;
        await LoadAsync(_fileOld, path, _fileNew, path);
    }

    private Task OnFileOldChangedAsync(Revision? revision)
    {
        _fileOld = revision;
        return LoadAsync(_fileOld, _selectedFile, _fileNew, _selectedFile);
    }

    private Task OnFileNewChangedAsync(Revision? revision)
    {
        _fileNew = revision;
        return LoadAsync(_fileOld, _selectedFile, _fileNew, _selectedFile);
    }

    private async Task OpenPullRequestAsync()
    {
        if (!int.TryParse(_pullRequestInput?.Trim().TrimStart('#'), out var number) || number <= 0)
        {
            _error = "Enter a pull request number, such as 12.";
            return;
        }

        _busy = true;
        try
        {
            await LoadPullRequestAsync(number);
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task LoadPullRequestAsync(int number)
    {
        _error = null;
        _pullRequest = null;
        _selectedChange = null;
        ClearComparison();
        try
        {
            _pullRequest = await _source!.GetPullRequestAsync(number);
            if (_pullRequest.Changes.Count == 0)
            {
                _notes.Add("This pull request doesn't change any Mermaid or Markdown files.");
            }
            else if (_pullRequest.Changes.Count == 1)
            {
                await SelectChangeAsync(_pullRequest.Changes[0]);
            }
        }
        catch (RemoteSourceException ex)
        {
            _error = ex.Message;
        }
    }

    private Task SelectChangeAsync(DiagramFileChange change)
    {
        _selectedChange = change;
        return LoadAsync(_pullRequest!.Base, change.OldPath, _pullRequest.Head, change.NewPath);
    }

    /// <summary>Loads both sides. A side that doesn't exist becomes a note rather than an error.</summary>
    private async Task LoadAsync(Revision? oldRevision, string? oldPath, Revision? newRevision, string? newPath)
    {
        ClearComparison();
        _error = null;
        var version = _loadVersion;
        var oldDocument = await LoadSideAsync(oldRevision, oldPath, "old");
        var newDocument = await LoadSideAsync(newRevision, newPath, "new");
        if (version == _loadVersion)
        {
            _oldDocument = oldDocument;
            _newDocument = newDocument;
            _oldSourceLabel = SourceLabel.For(_source?.Location.DisplayName, oldRevision, oldPath);
            _newSourceLabel = SourceLabel.For(_source?.Location.DisplayName, newRevision, newPath);
        }
    }

    private async Task<DiagramDocument?> LoadSideAsync(Revision? revision, string? path, string side)
    {
        if (_source is null || revision is null)
        {
            return null;
        }

        if (path is null)
        {
            _notes.Add($"The file doesn't exist on the {side} side ({revision.DisplayName}), so there's nothing to compare it with.");
            return null;
        }

        try
        {
            return await _source.LoadDocumentAsync(revision, path);
        }
        catch (RemoteSourceException ex) when (ex.Error == RemoteSourceError.NotFound)
        {
            _notes.Add($"{ex.Message} There's nothing to compare on the {side} side.");
        }
        catch (Exception ex) when (ex is RemoteSourceException or DocumentLoadException)
        {
            _error = ex.Message;
        }

        return null;
    }
}
