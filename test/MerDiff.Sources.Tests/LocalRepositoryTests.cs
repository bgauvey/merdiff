using LibGit2Sharp;
using MerDiff.Sources.Git;

namespace MerDiff.Sources.Tests;

/// <summary>Tests for reading diagrams from local Git repositories.</summary>
public sealed class LocalRepositoryTests : IDisposable
{
    private const string FlowV1 = "flowchart LR\n  A --> B\n";
    private const string FlowV2 = "flowchart LR\n  A --> B\n  B --> C\n";
    private const string DocWithDiagram = "# Doc\n```mermaid\nflowchart TD\n  X --> Y\n```\n";

    private readonly GitTestRepository _git = new();

    public void Dispose() => _git.Dispose();

    private LocalRepository Open() => LocalRepository.Open(_git.Root);

    private static string RealPath(string path)
    {
        var full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
        var dir = new DirectoryInfo(full);
        var parts = new Stack<string>();
        while (dir is not null)
        {
            if (dir.ResolveLinkTarget(returnFinalTarget: true) is { } target)
            {
                return Path.Combine([target.FullName, .. parts]);
            }

            parts.Push(dir.Name);
            dir = dir.Parent;
        }

        return full;
    }

    [Fact]
    public void Opens_from_a_subfolder_and_reports_repository_facts()
    {
        _git.Write("docs/a.mmd", FlowV1);
        _git.CommitAll("first");

        using var repo = LocalRepository.Open(Path.Combine(_git.Root, "docs"));

        // Compare real paths: on macOS the temp folder (/var) is a link to /private/var.
        Assert.Equal(RealPath(_git.Root), RealPath(repo.Info.RootPath));
        Assert.Equal(Path.GetFileName(_git.Root), repo.Info.Name);
        Assert.False(repo.Info.IsBare);
        Assert.True(repo.Info.HasCommits);
        Assert.NotNull(repo.Info.CurrentBranch);
    }

    [Theory]
    [InlineData("", LocalRepositoryError.InvalidPath)]
    [InlineData("/definitely/not/a/real/folder/merdiff", LocalRepositoryError.NotFound)]
    public void Rejects_bad_folders(string path, LocalRepositoryError error)
    {
        Assert.Equal(error, Assert.Throws<LocalRepositoryException>(() => LocalRepository.Open(path)).Error);
    }

    [Fact]
    public void Rejects_folders_outside_a_repository()
    {
        var folder = Path.Combine(Path.GetTempPath(), "merdiff-tests", "not-a-repo-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var ex = Assert.Throws<LocalRepositoryException>(() => LocalRepository.Open(folder));
            Assert.Equal(LocalRepositoryError.NotARepository, ex.Error);
        }
        finally
        {
            Directory.Delete(folder);
        }
    }

    [Fact]
    public void Lists_mermaid_files_and_markdown_that_mentions_mermaid()
    {
        _git.Write("a.mmd", FlowV1);
        _git.Write("docs/design.md", DocWithDiagram);
        _git.Write("README.md", "# No diagrams here");
        _git.Write("src/code.cs", "class C {}");
        _git.CommitAll("first");
        _git.Write("new.mermaid", FlowV1); // untracked
        File.Delete(Path.Combine(_git.Root, "a.mmd")); // deleted in the working copy only

        using var repo = Open();

        Assert.Equal(["a.mmd", "docs/design.md"], repo.ListDiagramFiles(Revision.Staged));
        Assert.Equal(["docs/design.md", "new.mermaid"], repo.ListDiagramFiles(Revision.WorkingCopy));
        var head = repo.ListRevisions().Single(r => r.Kind == RevisionKind.Head);
        Assert.Equal(["a.mmd", "docs/design.md"], repo.ListDiagramFiles(head));
    }

    [Fact]
    public async Task Loads_a_file_from_working_copy_index_head_and_history()
    {
        _git.Write("a.mmd", FlowV1);
        var first = _git.CommitAll("first");
        _git.Write("a.mmd", FlowV2);
        _git.CommitAll("second");
        _git.Write("a.mmd", "flowchart LR\n  staged\n");
        _git.Stage("a.mmd");
        _git.Write("a.mmd", "flowchart LR\n  working\n");

        using var repo = Open();
        var revisions = repo.ListFileRevisions("a.mmd");

        async Task<string> Text(Revision r) => (await repo.LoadDocumentAsync(r, "a.mmd")).Blocks[0].Text;
        Assert.Equal("flowchart LR\n  working\n", await Text(Revision.WorkingCopy));
        Assert.Equal("flowchart LR\n  staged\n", await Text(Revision.Staged));
        Assert.Equal(FlowV2, await Text(revisions.Single(r => r.Kind == RevisionKind.Head)));
        Assert.Equal(FlowV1, await Text(revisions.Single(r => r.Sha == first.Sha)));
    }

    [Fact]
    public void File_revisions_list_working_refs_then_history_newest_first()
    {
        _git.Write("a.mmd", FlowV1);
        _git.CommitAll("first");
        _git.Repo.ApplyTag("v1");
        _git.Write("other.mmd", FlowV1);
        _git.CommitAll("unrelated");
        _git.Write("a.mmd", FlowV2);
        _git.CommitAll("second");
        _git.Repo.CreateBranch("feature");

        using var repo = Open();
        var revisions = repo.ListFileRevisions("a.mmd");

        Assert.Equal(
            [RevisionKind.WorkingCopy, RevisionKind.Staged, RevisionKind.Head, RevisionKind.Branch, RevisionKind.Branch, RevisionKind.Tag,
             RevisionKind.Commit, RevisionKind.Commit],
            revisions.Select(r => r.Kind));
        Assert.Equal(["second", "first"], revisions.Where(r => r.Kind == RevisionKind.Commit).Select(r => r.Summary));
        Assert.Equal("v1", revisions.Single(r => r.Kind == RevisionKind.Tag).DisplayName);
        Assert.StartsWith(revisions[^1].ShortSha!, revisions[^1].DisplayName);
    }

    [Fact]
    public async Task History_follows_renames()
    {
        _git.Write("old-name.mmd", FlowV1);
        var first = _git.CommitAll("first");
        Directory.CreateDirectory(Path.Combine(_git.Root, "diagrams"));
        Commands.Move(_git.Repo, "old-name.mmd", "diagrams/new-name.mmd");
        _git.CommitAll("rename");

        using var repo = Open();
        var revisions = repo.ListFileRevisions("diagrams/new-name.mmd");

        var original = revisions.Single(r => r.Sha == first.Sha);
        Assert.Equal("old-name.mmd", original.FilePath);
        var doc = await repo.LoadDocumentAsync(original, "diagrams/new-name.mmd");
        Assert.Equal("old-name.mmd", doc.FileName);
        Assert.Equal(FlowV1, doc.Blocks[0].Text);
    }

    [Fact]
    public void History_follows_a_rename_after_earlier_edits()
    {
        // Regression: LibGit2Sharp's rename-following history fails when sorted by time alone and
        // commits share a timestamp (as quick successive commits do); it needs topological order.
        _git.Write("docs/checkout.mmd", FlowV1);
        var created = _git.CommitAll("create", sameTimestamp: true);
        _git.Write("docs/checkout.mmd", FlowV2);
        var edited = _git.CommitAll("edit", sameTimestamp: true);
        Directory.CreateDirectory(Path.Combine(_git.Root, "diagrams"));
        Commands.Move(_git.Repo, "docs/checkout.mmd", "diagrams/checkout-flow.mmd");
        var moved = _git.CommitAll("move", sameTimestamp: true);
        _git.Write("diagrams/checkout-flow.mmd", FlowV2 + "  C --> D\n");

        using var repo = Open();
        var history = repo.ListFileRevisions("diagrams/checkout-flow.mmd").Where(r => r.Kind == RevisionKind.Commit).ToList();

        Assert.Equal([moved.Sha, edited.Sha, created.Sha], history.Select(r => r.Sha));
        Assert.Equal([null, "docs/checkout.mmd", "docs/checkout.mmd"], history.Select(r => r.FilePath));
    }

    [Fact]
    public void Recent_commits_are_newest_first_even_with_tied_timestamps()
    {
        _git.Write("a.mmd", FlowV1);
        var first = _git.CommitAll("first", sameTimestamp: true);
        _git.Write("a.mmd", FlowV2);
        var second = _git.CommitAll("second", sameTimestamp: true);
        _git.Write("b.mmd", FlowV1);
        var third = _git.CommitAll("third", sameTimestamp: true);

        using var repo = Open();

        Assert.Equal(
            [third.Sha, second.Sha, first.Sha],
            repo.ListRevisions().Where(r => r.Kind == RevisionKind.Commit).Select(r => r.Sha));
    }

    [Fact]
    public void Refs_without_the_file_are_left_out()
    {
        _git.Write("a.mmd", FlowV1);
        _git.CommitAll("first");
        _git.Repo.ApplyTag("before-b");
        _git.Write("b.mmd", FlowV1);
        _git.CommitAll("add b");

        using var repo = Open();
        Assert.DoesNotContain(repo.ListFileRevisions("b.mmd"), r => r.DisplayName == "before-b");
        Assert.Contains(repo.ListFileRevisions("a.mmd"), r => r.DisplayName == "before-b");
    }

    [Fact]
    public void Lists_changed_diagram_files_between_commits_with_renames()
    {
        _git.Write("keep.mmd", FlowV1);
        _git.Write("change.mmd", FlowV1);
        _git.Write("remove.mmd", FlowV1);
        _git.Write("move-me.mmd", "flowchart LR\n  long --> enough --> to --> detect --> a --> rename\n");
        _git.Write("notes.md", "# Not a diagram");
        var first = _git.CommitAll("first");
        _git.Write("change.mmd", FlowV2);
        File.Delete(Path.Combine(_git.Root, "remove.mmd"));
        Commands.Move(_git.Repo, "move-me.mmd", "moved.mmd");
        _git.Write("added.md", DocWithDiagram);
        _git.Write("notes.md", "# Still not a diagram");
        var second = _git.CommitAll("second");

        using var repo = Open();
        var revisions = repo.ListRevisions();
        var oldRev = revisions.Single(r => r.Sha == first.Sha && r.Kind == RevisionKind.Commit);
        var newRev = revisions.Single(r => r.Sha == second.Sha && r.Kind == RevisionKind.Commit);

        Assert.Equal(
            [
                new DiagramFileChange(FileChangeStatus.Added, null, "added.md"),
                new DiagramFileChange(FileChangeStatus.Modified, "change.mmd", "change.mmd"),
                new DiagramFileChange(FileChangeStatus.Renamed, "move-me.mmd", "moved.mmd"),
                new DiagramFileChange(FileChangeStatus.Deleted, "remove.mmd", null),
            ],
            repo.ListChangedDiagramFiles(oldRev, newRev));

        // Reversing the revisions reverses the changes.
        Assert.Equal(
            [
                new DiagramFileChange(FileChangeStatus.Deleted, "added.md", null),
                new DiagramFileChange(FileChangeStatus.Modified, "change.mmd", "change.mmd"),
                new DiagramFileChange(FileChangeStatus.Renamed, "moved.mmd", "move-me.mmd"),
                new DiagramFileChange(FileChangeStatus.Added, null, "remove.mmd"),
            ],
            repo.ListChangedDiagramFiles(newRev, oldRev));
    }

    [Fact]
    public void Lists_changes_between_head_index_and_working_copy_in_either_direction()
    {
        _git.Write("a.mmd", FlowV1);
        _git.Write("b.mmd", FlowV1);
        _git.CommitAll("first");
        _git.Write("a.mmd", FlowV2);
        _git.Stage("a.mmd");
        _git.Write("b.mmd", FlowV2); // unstaged
        _git.Write("c.mmd", FlowV1); // untracked

        using var repo = Open();
        var head = repo.ListRevisions().Single(r => r.Kind == RevisionKind.Head);

        Assert.Equal(["a.mmd"], repo.ListChangedDiagramFiles(head, Revision.Staged).Select(c => c.Path));
        Assert.Equal(["a.mmd", "b.mmd", "c.mmd"], repo.ListChangedDiagramFiles(head, Revision.WorkingCopy).Select(c => c.Path));
        Assert.Equal(["b.mmd", "c.mmd"], repo.ListChangedDiagramFiles(Revision.Staged, Revision.WorkingCopy).Select(c => c.Path));

        var reversed = repo.ListChangedDiagramFiles(Revision.WorkingCopy, Revision.Staged);
        Assert.Equal(FileChangeStatus.Deleted, reversed.Single(c => c.Path == "c.mmd").Status);
        Assert.Equal(["a.mmd", "b.mmd", "c.mmd"], repo.ListChangedDiagramFiles(Revision.WorkingCopy, head).Select(c => c.Path));
        Assert.Empty(repo.ListChangedDiagramFiles(Revision.Staged, Revision.Staged));
    }

    [Theory]
    [InlineData("../outside.mmd")]
    [InlineData("/etc/hosts.mmd")]
    [InlineData("a/./b.mmd")]
    [InlineData("")]
    public async Task Rejects_paths_that_leave_the_repository(string path)
    {
        _git.Write("a.mmd", FlowV1);
        _git.CommitAll("first");
        using var repo = Open();

        var ex = await Assert.ThrowsAsync<LocalRepositoryException>(() => repo.LoadDocumentAsync(Revision.WorkingCopy, path));
        Assert.Equal(LocalRepositoryError.InvalidPath, ex.Error);
    }

    [Fact]
    public async Task Does_not_follow_symbolic_links_in_the_working_copy()
    {
        var outside = Path.Combine(Path.GetTempPath(), "merdiff-tests", "secret-" + Guid.NewGuid().ToString("N") + ".mmd");
        File.WriteAllText(outside, FlowV1);
        try
        {
            try
            {
                File.CreateSymbolicLink(Path.Combine(_git.Root, "link.mmd"), outside);
            }
            catch (Exception linkError) when (linkError is UnauthorizedAccessException or IOException)
            {
                // Windows needs Developer Mode or admin rights to create symbolic links; without
                // them there's no link to test, and none could exist in such a working copy either.
                return;
            }

            using var repo = Open();

            var ex = await Assert.ThrowsAsync<LocalRepositoryException>(() => repo.LoadDocumentAsync(Revision.WorkingCopy, "link.mmd"));
            Assert.Equal(LocalRepositoryError.InvalidPath, ex.Error);
        }
        finally
        {
            File.Delete(outside);
        }
    }

    [Fact]
    public async Task Missing_files_and_revisions_are_reported()
    {
        _git.Write("a.mmd", FlowV1);
        _git.CommitAll("first");
        using var repo = Open();
        var head = repo.ListRevisions().Single(r => r.Kind == RevisionKind.Head);

        var missingFile = await Assert.ThrowsAsync<LocalRepositoryException>(() => repo.LoadDocumentAsync(head, "nope.mmd"));
        Assert.Equal(LocalRepositoryError.FileNotFound, missingFile.Error);

        var gone = new Revision(RevisionKind.Branch, "refs/heads/deleted", "deleted");
        var missingRevision = await Assert.ThrowsAsync<LocalRepositoryException>(() => repo.LoadDocumentAsync(gone, "a.mmd"));
        Assert.Equal(LocalRepositoryError.RevisionNotFound, missingRevision.Error);
    }

    [Fact]
    public async Task Size_limit_applies_to_committed_files()
    {
        _git.Write("big.mmd", "flowchart LR\n" + new string('A', 5000));
        _git.CommitAll("big");
        using var repo = Open();
        var head = repo.ListRevisions().Single(r => r.Kind == RevisionKind.Head);

        var ex = await Assert.ThrowsAsync<DocumentLoadException>(() => repo.LoadDocumentAsync(head, "big.mmd", maxBytes: 1024));
        Assert.Equal(DocumentLoadError.TooLarge, ex.Error);
    }

    [Fact]
    public void New_repository_without_commits_offers_only_working_revisions()
    {
        _git.Write("a.mmd", FlowV1);
        using var repo = Open();

        Assert.False(repo.Info.HasCommits);
        Assert.Equal([Revision.WorkingCopy, Revision.Staged], repo.ListRevisions());
        Assert.Equal([Revision.WorkingCopy, Revision.Staged], repo.ListFileRevisions("a.mmd"));
    }

    [Fact]
    public void Bare_repositories_have_no_working_copy()
    {
        using var bare = new GitTestRepository(bare: true);
        using var repo = LocalRepository.Open(bare.Root);

        Assert.True(repo.Info.IsBare);
        Assert.Empty(repo.ListRevisions());
        var ex = Assert.Throws<LocalRepositoryException>(() => repo.ListDiagramFiles(Revision.WorkingCopy));
        Assert.Equal(LocalRepositoryError.NoWorkingCopy, ex.Error);
    }
}
