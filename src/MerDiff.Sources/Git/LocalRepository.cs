using System.Text;
using LibGit2Sharp;

namespace MerDiff.Sources.Git;

/// <summary>
/// Read-only access to a Git repository on this machine: lists diagram files and revisions, finds
/// the diagram files changed between two revisions, and loads a file from any revision, including
/// the working copy and the index. Nothing is ever written to the repository.
/// </summary>
/// <remarks>
/// Instances are thread-safe; calls are serialized because LibGit2Sharp repositories are not.
/// Markdown files are only treated as diagram files when they mention <c>mermaid</c>.
/// </remarks>
public sealed class LocalRepository : IDisposable
{
    /// <summary>The most entries returned from a file's history by default.</summary>
    public const int DefaultHistoryLimit = 100;

    private readonly Repository _repo;
    private readonly Lock _gate = new();
    private readonly string? _workdir;

    private LocalRepository(Repository repo)
    {
        _repo = repo;
        _workdir = repo.Info.WorkingDirectory is { } wd ? Path.GetFullPath(wd) : null;
        var root = _workdir ?? Path.GetFullPath(repo.Info.Path);
        Info = new RepositoryInfo(
            root,
            new DirectoryInfo(root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)).Name,
            repo.Info.IsBare,
            repo.Info.IsHeadDetached ? null : repo.Head.FriendlyName,
            !repo.Info.IsHeadUnborn);
    }

    /// <summary>Facts about the repository.</summary>
    public RepositoryInfo Info { get; }

    /// <summary>Opens the repository that contains <paramref name="path"/>.</summary>
    /// <param name="path">The repository folder or any folder inside it. A leading <c>~</c> means the home folder.</param>
    /// <returns>The opened repository. Dispose it when done.</returns>
    /// <exception cref="LocalRepositoryException">The folder doesn't exist or isn't inside a repository.</exception>
    public static LocalRepository Open(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new LocalRepositoryException(LocalRepositoryError.InvalidPath, "Enter the path of a folder in a Git repository.");
        }

        var expanded = path.Trim();
        if (expanded == "~" || expanded.StartsWith("~/", StringComparison.Ordinal))
        {
            expanded = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + expanded[1..];
        }

        string full;
        try
        {
            full = Path.GetFullPath(expanded);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new LocalRepositoryException(LocalRepositoryError.InvalidPath, $"'{path}' isn't a valid folder path.", ex);
        }

        if (!Directory.Exists(full))
        {
            throw new LocalRepositoryException(LocalRepositoryError.NotFound, $"The folder '{full}' doesn't exist.");
        }

        var gitDir = Repository.Discover(full);
        if (gitDir is null)
        {
            throw new LocalRepositoryException(LocalRepositoryError.NotARepository, $"'{full}' isn't inside a Git repository.");
        }

        try
        {
            return new LocalRepository(new Repository(gitDir));
        }
        catch (LibGit2SharpException ex)
        {
            throw new LocalRepositoryException(LocalRepositoryError.NotARepository, $"'{full}' couldn't be opened as a Git repository: {ex.Message}", ex);
        }
    }

    /// <summary>Lists the Mermaid and Markdown-with-Mermaid files in a revision.</summary>
    /// <param name="revision">The revision to list. For the working copy, untracked (but not ignored) files are included.</param>
    /// <returns>Repository-relative paths with <c>/</c> separators, sorted.</returns>
    /// <exception cref="LocalRepositoryException">The revision doesn't exist, or a working copy was requested from a bare repository.</exception>
    public IReadOnlyList<string> ListDiagramFiles(Revision revision)
    {
        lock (_gate)
        {
            IEnumerable<string> candidates = revision.Kind switch
            {
                RevisionKind.WorkingCopy => WorkingCopyFiles(),
                RevisionKind.Staged => RequireIndex().Select(e => Normalize(e.Path)),
                _ => Walk(ResolveCommit(revision).Tree),
            };

            return candidates
                .Where(DiagramDocumentLoader.IsSupported)
                .Distinct(StringComparer.Ordinal)
                .Where(p => IsDiagramFile(revision, p))
                .Order(StringComparer.Ordinal)
                .ToList();
        }
    }

    /// <summary>
    /// Lists the revisions a file can be compared at: working copy, staged, <c>HEAD</c>, the branches
    /// and tags that contain the file, then the commits that changed it, newest first. History
    /// follows renames; such entries carry the file's older path in <see cref="Revision.FilePath"/>.
    /// </summary>
    /// <param name="path">The file's current repository-relative path.</param>
    /// <param name="historyLimit">The most history commits to return.</param>
    /// <returns>The revisions, in picker order.</returns>
    /// <exception cref="LocalRepositoryException">The path is invalid.</exception>
    public IReadOnlyList<Revision> ListFileRevisions(string path, int historyLimit = DefaultHistoryLimit)
    {
        path = ValidatePath(path);
        lock (_gate)
        {
            var result = new List<Revision>();
            AddWorkingRevisions(result);
            if (!Info.HasCommits)
            {
                return result;
            }

            result.AddRange(RefRevisions().Where(r => ResolveCommit(r)[path] is not null));

            try
            {
                // Topological order is required: LibGit2Sharp's rename-following walk fails when sorted
                // by time alone and commits share a timestamp.
                var filter = new CommitFilter { SortBy = CommitSortStrategies.Topological | CommitSortStrategies.Time };
                var history = _repo.Commits.QueryBy(path, filter)
                    .Take(historyLimit)
                    .Select(entry => FromCommit(entry.Commit, Normalize(entry.Path) is var at && at != path ? at : null));
                result.AddRange(history);
            }
            catch (LibGit2SharpException)
            {
                // The file has no committed history (for example, it's untracked); refs and working revisions remain.
            }

            return result;
        }
    }

    /// <summary>
    /// Lists revisions for comparing the whole repository: working copy, staged, <c>HEAD</c>, local and
    /// remote-tracking branches, tags, and the most recent commits on <c>HEAD</c>.
    /// </summary>
    /// <param name="commitLimit">The most recent commits to include.</param>
    /// <returns>The revisions, in picker order.</returns>
    public IReadOnlyList<Revision> ListRevisions(int commitLimit = 50)
    {
        lock (_gate)
        {
            var result = new List<Revision>();
            AddWorkingRevisions(result);
            if (Info.HasCommits)
            {
                result.AddRange(RefRevisions());
                var newestFirst = new CommitFilter { SortBy = CommitSortStrategies.Topological | CommitSortStrategies.Time };
                result.AddRange(_repo.Commits.QueryBy(newestFirst).Take(commitLimit).Select(c => FromCommit(c, null)));
            }

            return result;
        }
    }

    /// <summary>
    /// Lists the diagram files that differ between two revisions, detecting renames. In the working
    /// copy, untracked files that aren't ignored count as added.
    /// </summary>
    /// <param name="oldRevision">The old revision.</param>
    /// <param name="newRevision">The new revision.</param>
    /// <returns>The changed diagram files, sorted by path.</returns>
    /// <exception cref="LocalRepositoryException">A revision doesn't exist, or a bare repository was asked for its working copy or index.</exception>
    public IReadOnlyList<DiagramFileChange> ListChangedDiagramFiles(Revision oldRevision, Revision newRevision)
    {
        lock (_gate)
        {
            var options = new CompareOptions { Similarity = SimilarityOptions.Renames };
            TreeChanges changes;
            var swapped = false;

            if (oldRevision.IsCommit && newRevision.IsCommit)
            {
                changes = _repo.Diff.Compare<TreeChanges>(ResolveCommit(oldRevision).Tree, ResolveCommit(newRevision).Tree, options);
            }
            else if (oldRevision.IsCommit || newRevision.IsCommit)
            {
                // LibGit2Sharp only diffs from a tree to the index or working copy, so diff the other
                // way round when the commit is the new side, then swap the result.
                swapped = !oldRevision.IsCommit;
                var (commitSide, otherSide) = swapped ? (newRevision, oldRevision) : (oldRevision, newRevision);
                RequireWorkdir();
                var targets = otherSide.Kind == RevisionKind.Staged
                    ? DiffTargets.Index
                    : DiffTargets.Index | DiffTargets.WorkingDirectory;
                changes = _repo.Diff.Compare<TreeChanges>(ResolveCommit(commitSide).Tree, targets, null, null, options);
            }
            else if (oldRevision.Kind == newRevision.Kind)
            {
                return [];
            }
            else
            {
                RequireWorkdir();
                swapped = oldRevision.Kind == RevisionKind.WorkingCopy;
                changes = _repo.Diff.Compare<TreeChanges>(null, includeUntracked: true, null, options);
            }

            var result = new List<DiagramFileChange>();
            foreach (var change in changes)
            {
                if (ToChange(change, swapped) is not { } c)
                {
                    continue;
                }

                var isDiagram =
                    (c.OldPath is not null && DiagramDocumentLoader.IsSupported(c.OldPath) && IsDiagramFile(oldRevision, c.OldPath)) ||
                    (c.NewPath is not null && DiagramDocumentLoader.IsSupported(c.NewPath) && IsDiagramFile(newRevision, c.NewPath));
                if (isDiagram)
                {
                    result.Add(c);
                }
            }

            return result.OrderBy(c => c.Path, StringComparer.Ordinal).ToList();
        }
    }

    /// <summary>Loads a file from a revision as a diagram document.</summary>
    /// <param name="revision">The revision. Its <see cref="Revision.FilePath"/>, when set, overrides <paramref name="path"/>.</param>
    /// <param name="path">The repository-relative path.</param>
    /// <param name="maxBytes">The largest file accepted.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The loaded document, named by its repository-relative path.</returns>
    /// <exception cref="LocalRepositoryException">The revision or file doesn't exist, or the path is invalid.</exception>
    /// <exception cref="DocumentLoadException">The file is too large, isn't text, or has an unsupported extension.</exception>
    public async Task<DiagramDocument> LoadDocumentAsync(
        Revision revision,
        string path,
        long maxBytes = DiagramDocumentLoader.DefaultMaxBytes,
        CancellationToken cancellationToken = default)
    {
        var filePath = ValidatePath(revision.FilePath ?? path);
        byte[] bytes;
        lock (_gate)
        {
            bytes = ReadBytes(revision, filePath, maxBytes)
                    ?? throw new LocalRepositoryException(
                        LocalRepositoryError.FileNotFound, $"'{filePath}' doesn't exist in {Describe(revision)}.");
        }

        using var stream = new MemoryStream(bytes, writable: false);
        return await DiagramDocumentLoader.LoadAsync(stream, filePath, maxBytes, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            _repo.Dispose();
        }
    }

    private static string Normalize(string path) => path.Replace('\\', '/');

    /// <summary>Accepts only relative paths that stay inside the repository.</summary>
    private static string ValidatePath(string path)
    {
        var p = Normalize(path.Trim());
        if (p.Length == 0 || p.StartsWith('/') || Path.IsPathRooted(p) || p.Split('/').Any(s => s is ".." or "." or ""))
        {
            throw new LocalRepositoryException(LocalRepositoryError.InvalidPath, $"'{path}' isn't a valid path inside the repository.");
        }

        return p;
    }

    private static string Describe(Revision revision) => revision.Kind switch
    {
        RevisionKind.WorkingCopy => "the working copy",
        RevisionKind.Staged => "the staged changes",
        _ => $"'{revision.DisplayName}'",
    };

    private static Revision FromCommit(Commit commit, string? filePath) =>
        new(
            RevisionKind.Commit,
            commit.Sha,
            $"{commit.Sha[..7]} {commit.MessageShort}",
            commit.Sha,
            commit.Author.When,
            commit.MessageShort,
            filePath);

    private static IEnumerable<string> Walk(Tree tree)
    {
        foreach (var entry in tree)
        {
            if (entry.TargetType == TreeEntryTargetType.Tree)
            {
                foreach (var p in Walk((Tree)entry.Target))
                {
                    yield return p;
                }
            }
            else if (entry.TargetType == TreeEntryTargetType.Blob && entry.Mode != Mode.SymbolicLink)
            {
                yield return Normalize(entry.Path);
            }
        }
    }

    private static DiagramFileChange? ToChange(TreeEntryChanges change, bool swapped)
    {
        var oldPath = Normalize(change.OldPath);
        var newPath = Normalize(change.Path);
        DiagramFileChange? c = change.Status switch
        {
            ChangeKind.Added or ChangeKind.Copied or ChangeKind.Untracked => new(FileChangeStatus.Added, null, newPath),
            ChangeKind.Deleted => new(FileChangeStatus.Deleted, oldPath, null),
            ChangeKind.Modified or ChangeKind.TypeChanged or ChangeKind.Conflicted => new(FileChangeStatus.Modified, oldPath, newPath),
            ChangeKind.Renamed => new(FileChangeStatus.Renamed, oldPath, newPath),
            _ => null,
        };

        if (c is null || !swapped)
        {
            return c;
        }

        var status = c.Status switch
        {
            FileChangeStatus.Added => FileChangeStatus.Deleted,
            FileChangeStatus.Deleted => FileChangeStatus.Added,
            _ => c.Status,
        };
        return new DiagramFileChange(status, c.NewPath, c.OldPath);
    }

    private void AddWorkingRevisions(List<Revision> result)
    {
        if (_workdir is not null)
        {
            result.Add(Revision.WorkingCopy);
            result.Add(Revision.Staged);
        }
    }

    /// <summary><c>HEAD</c>, local branches, remote-tracking branches, then tags.</summary>
    private IEnumerable<Revision> RefRevisions()
    {
        var head = _repo.Head.Tip;
        var headName = _repo.Info.IsHeadDetached ? $"detached at {head.Sha[..7]}" : _repo.Head.FriendlyName;
        yield return new Revision(RevisionKind.Head, "HEAD", $"HEAD ({headName})", head.Sha, head.Author.When, head.MessageShort);

        foreach (var branch in _repo.Branches
                     .Where(b => b.Tip is not null && !b.CanonicalName.EndsWith("/HEAD", StringComparison.Ordinal))
                     .OrderBy(b => b.IsRemote)
                     .ThenBy(b => b.FriendlyName, StringComparer.Ordinal))
        {
            yield return new Revision(
                RevisionKind.Branch, branch.CanonicalName, branch.FriendlyName,
                branch.Tip.Sha, branch.Tip.Author.When, branch.Tip.MessageShort);
        }

        foreach (var tag in _repo.Tags.OrderBy(t => t.FriendlyName, StringComparer.Ordinal))
        {
            if (tag.PeeledTarget is Commit commit)
            {
                yield return new Revision(RevisionKind.Tag, tag.CanonicalName, tag.FriendlyName, commit.Sha, commit.Author.When, commit.MessageShort);
            }
        }
    }

    private Commit ResolveCommit(Revision revision)
    {
        Commit? commit = revision.Kind switch
        {
            RevisionKind.Head => _repo.Head.Tip,
            RevisionKind.Branch => _repo.Branches[revision.Key]?.Tip,
            RevisionKind.Tag => _repo.Tags[revision.Key]?.PeeledTarget as Commit,
            RevisionKind.Commit => _repo.Lookup<Commit>(revision.Key),
            _ => throw new ArgumentException($"{revision.Kind} isn't a commit revision.", nameof(revision)),
        };

        return commit ?? throw new LocalRepositoryException(
            LocalRepositoryError.RevisionNotFound, $"'{revision.DisplayName}' no longer exists in this repository.");
    }

    private string RequireWorkdir() =>
        _workdir ?? throw new LocalRepositoryException(
            LocalRepositoryError.NoWorkingCopy, "This is a bare repository, so it has no working copy or staged changes.");

    private LibGit2Sharp.Index RequireIndex()
    {
        RequireWorkdir();
        return _repo.Index;
    }

    /// <summary>Tracked files still on disk, plus untracked files that aren't ignored.</summary>
    private IEnumerable<string> WorkingCopyFiles()
    {
        var workdir = RequireWorkdir();
        var tracked = _repo.Index.Select(e => Normalize(e.Path)).Where(p => File.Exists(Path.Combine(workdir, p)));
        var untracked = _repo.RetrieveStatus(new StatusOptions { IncludeUntracked = true, RecurseUntrackedDirs = true, IncludeIgnored = false })
            .Untracked.Select(e => Normalize(e.FilePath));
        return tracked.Concat(untracked);
    }

    /// <summary>Mermaid files always count; Markdown files only when they mention <c>mermaid</c>.</summary>
    private bool IsDiagramFile(Revision revision, string path)
    {
        var format = DiagramDocumentLoader.SupportedExtensions[Path.GetExtension(path)];
        if (format == DocumentFormat.Mermaid)
        {
            return true;
        }

        try
        {
            var bytes = ReadBytes(revision, path, DiagramDocumentLoader.DefaultMaxBytes);
            return bytes is not null && Encoding.UTF8.GetString(bytes).Contains("mermaid", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is DocumentLoadException or LocalRepositoryException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Reads a file's bytes from a revision, or returns null when it doesn't exist there.</summary>
    private byte[]? ReadBytes(Revision revision, string path, long maxBytes)
    {
        Blob? blob;
        switch (revision.Kind)
        {
            case RevisionKind.WorkingCopy:
                return ReadWorkingCopyFile(path, maxBytes);
            case RevisionKind.Staged:
                var entry = RequireIndex()[path];
                blob = entry is null ? null : _repo.Lookup<Blob>(entry.Id);
                break;
            default:
                var treeEntry = ResolveCommit(revision)[path];
                blob = treeEntry is { TargetType: TreeEntryTargetType.Blob } && treeEntry.Mode != Mode.SymbolicLink
                    ? (Blob)treeEntry.Target
                    : null;
                break;
        }

        if (blob is null)
        {
            return null;
        }

        if (blob.Size > maxBytes)
        {
            throw TooLarge(path, maxBytes);
        }

        using var content = blob.GetContentStream();
        using var copy = new MemoryStream((int)blob.Size);
        content.CopyTo(copy);
        return copy.ToArray();
    }

    private byte[]? ReadWorkingCopyFile(string path, long maxBytes)
    {
        var workdir = RequireWorkdir();
        var full = Path.GetFullPath(Path.Combine(workdir, path));
        var root = workdir.EndsWith(Path.DirectorySeparatorChar) ? workdir : workdir + Path.DirectorySeparatorChar;
        if (!full.StartsWith(root, StringComparison.Ordinal))
        {
            throw new LocalRepositoryException(LocalRepositoryError.InvalidPath, $"'{path}' is outside the repository.");
        }

        var file = new FileInfo(full);
        if (!file.Exists)
        {
            return null;
        }

        // Don't follow links: a link could point anywhere on the machine.
        if (file.LinkTarget is not null)
        {
            throw new LocalRepositoryException(LocalRepositoryError.InvalidPath, $"'{path}' is a symbolic link, which MerDiff doesn't follow.");
        }

        if (file.Length > maxBytes)
        {
            throw TooLarge(path, maxBytes);
        }

        return File.ReadAllBytes(full);
    }

    private static DocumentLoadException TooLarge(string path, long maxBytes) =>
        new(DocumentLoadError.TooLarge, path, $"'{path}' is larger than the {DiagramDocumentLoader.FormatSize(maxBytes)} limit.");
}
