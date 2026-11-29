using System.Net;
using MerDiff.Sources.Git;
using MerDiff.Sources.Remote;

namespace MerDiff.Sources.Tests;

/// <summary>Tests for the GitHub source, against canned API responses.</summary>
public class GitHubSourceTests
{
    private const string Repo = "/repos/octo/repo";
    private static readonly RemoteLocation Location = new(RemoteProvider.GitHub, "octo", null, "repo");

    private readonly FakeHttpHandler _http = new();

    private GitHubSource Source(string? token = null) => new(new HttpClient(_http), Location, token);

    private FakeHttpHandler WithRepository() =>
        _http.On(Repo, """{ "full_name": "octo/repo", "default_branch": "main", "html_url": "https://github.com/octo/repo" }""");

    [Fact]
    public async Task Lists_default_branch_then_branches_then_tags()
    {
        WithRepository()
            .On($"{Repo}/branches", """[{ "name": "main", "commit": { "sha": "aaa1111" } }, { "name": "feature", "commit": { "sha": "bbb2222" } }]""")
            .On($"{Repo}/tags", """[{ "name": "v1", "commit": { "sha": "ccc3333" } }]""");

        var revisions = await Source().ListRevisionsAsync();

        Assert.Equal(
            [(RevisionKind.Head, "main", "aaa1111"), (RevisionKind.Branch, "feature", "bbb2222"), (RevisionKind.Tag, "v1", "ccc3333")],
            revisions.Select(r => (r.Kind, r.Key, r.Sha)));
    }

    [Fact]
    public async Task Lists_diagram_files_from_the_recursive_tree()
    {
        _http.On($"{Repo}/git/trees/abc?recursive=1", """
            { "truncated": true, "tree": [
                { "path": "docs", "type": "tree" },
                { "path": "docs/flow.mmd", "type": "blob" },
                { "path": "README.md", "type": "blob" },
                { "path": "src/app.cs", "type": "blob" }
            ] }
            """);

        var files = await Source().ListDiagramFilesAsync(new Revision(RevisionKind.Commit, "abc", "abc", "abc"));

        Assert.Equal(["README.md", "docs/flow.mmd"], files.Paths);
        Assert.True(files.Truncated);
    }

    [Fact]
    public async Task Lists_file_history_as_commit_revisions()
    {
        _http.On($"{Repo}/commits?path=docs/flow.mmd&sha=main", """
            [{ "sha": "1234567890", "commit": { "message": "Add delivery\n\nDetails", "author": { "date": "2026-11-01T10:00:00Z" } } }]
            """);

        var history = await Source().ListFileHistoryAsync("docs/flow.mmd", new Revision(RevisionKind.Head, "main", "main"));

        var commit = Assert.Single(history);
        Assert.Equal(("1234567890", "1234567 Add delivery", "Add delivery"), (commit.Sha, commit.DisplayName, commit.Summary));
        Assert.Equal(new DateTimeOffset(2026, 11, 1, 10, 0, 0, TimeSpan.Zero), commit.When);
    }

    [Fact]
    public async Task Loads_raw_file_content_at_a_revision()
    {
        _http.On($"{Repo}/contents/docs/flow.mmd?ref=abc", "flowchart LR\n  A --> B", contentType: "application/vnd.github.raw");

        var doc = await Source().LoadDocumentAsync(new Revision(RevisionKind.Commit, "abc", "abc", "abc"), "docs/flow.mmd");

        Assert.Equal("flowchart LR\n  A --> B", doc.Blocks[0].Text);
        Assert.Equal("application/vnd.github.raw", Assert.Single(_http.Requests).Headers.Accept.Single().MediaType);
    }

    [Fact]
    public async Task Pull_request_compares_merge_base_with_head_and_lists_diagram_files()
    {
        _http.On($"{Repo}/pulls/7", """
                { "title": "New flow", "html_url": "https://github.com/octo/repo/pull/7",
                  "base": { "sha": "base0000000", "ref": "main" }, "head": { "sha": "head0000000", "ref": "feature" } }
                """)
            .On($"{Repo}/compare/base0000000...head0000000", """{ "merge_base_commit": { "sha": "merge000000" } }""")
            .On($"{Repo}/pulls/7/files", """
                [{ "filename": "docs/new.mmd", "status": "added" },
                 { "filename": "docs/flow.md", "status": "modified" },
                 { "filename": "docs/moved.mmd", "previous_filename": "old/moved.mmd", "status": "renamed" },
                 { "filename": "old.mermaid", "status": "removed" },
                 { "filename": "src/app.cs", "status": "modified" }]
                """);

        var pr = await Source().GetPullRequestAsync(7);

        Assert.Equal(("New flow", "merge000000", "head0000000"), (pr.Title, pr.Base.Sha, pr.Head.Sha));
        Assert.Equal(
            [
                new DiagramFileChange(FileChangeStatus.Modified, "docs/flow.md", "docs/flow.md"),
                new DiagramFileChange(FileChangeStatus.Renamed, "old/moved.mmd", "docs/moved.mmd"),
                new DiagramFileChange(FileChangeStatus.Added, null, "docs/new.mmd"),
                new DiagramFileChange(FileChangeStatus.Deleted, "old.mermaid", null),
            ],
            pr.Changes);
    }

    [Fact]
    public async Task Sends_only_reads_to_the_api_host_with_the_token_when_given()
    {
        WithRepository();
        await Source("secret-token").GetRepositoryAsync();
        await Source().GetRepositoryAsync();

        Assert.All(_http.Requests, r =>
        {
            Assert.Equal(HttpMethod.Get, r.Method);
            Assert.Equal("api.github.com", r.RequestUri!.Host);
            Assert.Equal("MerDiff", r.Headers.UserAgent.First().Product!.Name);
        });
        Assert.Equal(("Bearer", "secret-token"), (_http.Requests[0].Headers.Authorization!.Scheme, _http.Requests[0].Headers.Authorization!.Parameter));
        Assert.Null(_http.Requests[1].Headers.Authorization);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, null, RemoteSourceError.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden, null, RemoteSourceError.Forbidden)]
    [InlineData(HttpStatusCode.Forbidden, "0", RemoteSourceError.RateLimited)]
    [InlineData(HttpStatusCode.NotFound, null, RemoteSourceError.NotFound)]
    [InlineData(HttpStatusCode.BadGateway, null, RemoteSourceError.Unavailable)]
    public async Task Maps_errors(HttpStatusCode status, string? rateLimitRemaining, RemoteSourceError expected)
    {
        _http.On(Repo, "{}", status, headers: rateLimitRemaining is null ? [] : [("x-ratelimit-remaining", rateLimitRemaining), ("x-ratelimit-reset", "1800000000")]);

        var ex = await Assert.ThrowsAsync<RemoteSourceException>(() => Source("secret-token").GetRepositoryAsync());

        Assert.Equal(expected, ex.Error);
        Assert.DoesNotContain("secret-token", ex.Message);
    }

    [Fact]
    public async Task Missing_file_is_not_found()
    {
        var ex = await Assert.ThrowsAsync<RemoteSourceException>(
            () => Source().LoadDocumentAsync(new Revision(RevisionKind.Head, "main", "main"), "nope.mmd"));
        Assert.Equal(RemoteSourceError.NotFound, ex.Error);
        Assert.Contains("nope.mmd", ex.Message);
    }
}
