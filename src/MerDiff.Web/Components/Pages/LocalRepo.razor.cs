using MerDiff.Sources;
using MerDiff.Sources.Git;
using MerDiff.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Options;

namespace MerDiff.Web.Components.Pages;

/// <summary>
/// The Local Repo page. After opening a repository, the user either picks one file and two of its
/// revisions, or picks two revisions and one of the diagram files that changed between them.
/// Defaults: old = <c>HEAD</c>, new = working copy.
/// </summary>
public sealed partial class LocalRepo : IDisposable
{
    private LocalRepository? _repo;
    private string? _initialPath;
    private IReadOnlyList<string> _recent = [];
    private string? _repoError;
    private bool _busy;
    private bool _changedFilesMode;

    // One file mode
    private Revision? _listingRevision;
    private IReadOnlyList<string> _files = [];
    private string? _selectedFile;
    private IReadOnlyList<Revision> _fileRevisions = [];
    private Revision? _fileOld;
    private Revision? _fileNew;

    // Changed files mode
    private IReadOnlyList<Revision> _revisions = [];
    private Revision? _changesOld;
    private Revision? _changesNew;
    private IReadOnlyList<DiagramFileChange>? _changes;
    private DiagramFileChange? _selectedChange;

    // The comparison
    private DiagramDocument? _oldDocument;
    private DiagramDocument? _newDocument;
    private readonly List<string> _notes = [];
    private string? _loadError;
    private int _loadVersion;
    private string? _oldSourceLabel;
    private string? _newSourceLabel;

    /// <summary>Remembers recently opened repositories.</summary>
    [Inject]
    public required RecentRepositoryStore RecentRepositories { get; set; }

    /// <summary>App settings, including the repository passed on the command line.</summary>
    [Inject]
    public required IOptions<MerDiffOptions> Options { get; set; }

    /// <inheritdoc />
    public void Dispose() => _repo?.Dispose();

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        _recent = RecentRepositories.GetAll();
        _initialPath = Options.Value.DefaultRepository ?? _recent.FirstOrDefault();
        if (Options.Value.DefaultRepository is { } path)
        {
            await OpenAsync(path);
        }
    }

    private async Task OpenAsync(string path)
    {
        _busy = true;
        _repoError = null;
        try
        {
            var repo = await Task.Run(() => LocalRepository.Open(path));
            CloseRepository();
            _repo = repo;
            RecentRepositories.Add(repo.Info.RootPath);
            _recent = RecentRepositories.GetAll();

            _revisions = await Task.Run(() => repo.ListRevisions());
            _listingRevision = repo.Info.IsBare ? _revisions.FirstOrDefault(r => r.Kind == RevisionKind.Head) : Revision.WorkingCopy;
            _files = _listingRevision is null ? [] : await Task.Run(() => repo.ListDiagramFiles(_listingRevision));
            _changesOld = _revisions.FirstOrDefault(r => r.Kind == RevisionKind.Head);
            _changesNew = _revisions.FirstOrDefault(r => r.Kind == RevisionKind.WorkingCopy);
        }
        catch (LocalRepositoryException ex)
        {
            _repoError = ex.Message;
        }
        finally
        {
            _busy = false;
        }
    }

    private void CloseRepository()
    {
        _repo?.Dispose();
        _repo = null;
        _files = [];
        _selectedFile = null;
        _fileRevisions = [];
        _fileOld = _fileNew = null;
        _revisions = [];
        _changesOld = _changesNew = null;
        _changes = null;
        _selectedChange = null;
        ClearComparison();
    }

    private void ClearComparison()
    {
        _loadVersion++;
        _oldDocument = _newDocument = null;
        _notes.Clear();
        _loadError = null;
    }

    private async Task SetModeAsync(bool changedFiles)
    {
        if (_changedFilesMode == changedFiles)
        {
            return;
        }

        _changedFilesMode = changedFiles;
        ClearComparison();
        if (changedFiles)
        {
            _selectedChange = null;
            await RefreshChangesAsync();
        }
        else if (_selectedFile is not null)
        {
            await LoadAsync(_fileOld, _selectedFile, _fileNew, _selectedFile);
        }
    }

    private async Task SelectFileAsync(string path)
    {
        if (_repo is not { } repo)
        {
            return;
        }

        _selectedFile = path;
        ClearComparison();
        try
        {
            _fileRevisions = await Task.Run(() => repo.ListFileRevisions(path));
        }
        catch (LocalRepositoryException ex)
        {
            _fileRevisions = [];
            _fileOld = _fileNew = null;
            _loadError = ex.Message;
            return;
        }

        _fileOld = _fileRevisions.FirstOrDefault(r => r.Kind == RevisionKind.Head)
                   ?? _fileRevisions.FirstOrDefault(r => r.Kind == RevisionKind.Commit)
                   ?? _fileRevisions.FirstOrDefault(r => r.Kind == RevisionKind.Staged);
        _fileNew = _fileRevisions.FirstOrDefault(r => r.Kind == RevisionKind.WorkingCopy)
                   ?? _fileRevisions.FirstOrDefault(r => r.Kind == RevisionKind.Head);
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

    private Task OnChangesOldChangedAsync(Revision? revision)
    {
        _changesOld = revision;
        return RefreshChangesAsync();
    }

    private Task OnChangesNewChangedAsync(Revision? revision)
    {
        _changesNew = revision;
        return RefreshChangesAsync();
    }

    private async Task RefreshChangesAsync()
    {
        ClearComparison();
        _selectedChange = null;
        _changes = null;
        if (_repo is not { } repo || _changesOld is not { } oldRev || _changesNew is not { } newRev)
        {
            return;
        }

        try
        {
            _changes = await Task.Run(() => repo.ListChangedDiagramFiles(oldRev, newRev));
        }
        catch (LocalRepositoryException ex)
        {
            _loadError = ex.Message;
        }
    }

    private Task SelectChangeAsync(DiagramFileChange change)
    {
        _selectedChange = change;
        return LoadAsync(_changesOld, change.OldPath, _changesNew, change.NewPath);
    }

    /// <summary>Loads both sides. A side that doesn't exist becomes a note rather than an error.</summary>
    private async Task LoadAsync(Revision? oldRevision, string? oldPath, Revision? newRevision, string? newPath)
    {
        ClearComparison();
        var version = _loadVersion;
        var oldDocument = await LoadSideAsync(oldRevision, oldPath, "old");
        var newDocument = await LoadSideAsync(newRevision, newPath, "new");

        // Ignore results from an earlier selection that finished after a newer one started.
        if (version == _loadVersion)
        {
            _oldDocument = oldDocument;
            _newDocument = newDocument;
            _oldSourceLabel = SourceLabel.For(_repo?.Info.Name, oldRevision, oldPath);
            _newSourceLabel = SourceLabel.For(_repo?.Info.Name, newRevision, newPath);
        }
    }

    private async Task<DiagramDocument?> LoadSideAsync(Revision? revision, string? path, string side)
    {
        if (_repo is not { } repo || revision is null)
        {
            return null;
        }

        if (path is null)
        {
            _notes.Add($"The file doesn't exist in the {side} revision ({revision.DisplayName}), so there's nothing to compare it with.");
            return null;
        }

        try
        {
            return await repo.LoadDocumentAsync(revision, path);
        }
        catch (LocalRepositoryException ex) when (ex.Error == LocalRepositoryError.FileNotFound)
        {
            _notes.Add($"{ex.Message} There's nothing to compare on the {side} side.");
        }
        catch (Exception ex) when (ex is LocalRepositoryException or DocumentLoadException)
        {
            _loadError = ex.Message;
        }

        return null;
    }
}
