using System.Net;
using System.Text;
using MerDiff.Sources.Git;
using MerDiff.Sources.Remote;

namespace MerDiff.Sources.Tests;

/// <summary>Tests for the Azure DevOps source, against canned API responses.</summary>
public class AzureDevOpsSourceTests
{
    private const string Repo = "/contoso/Web Team/_apis/git/repositories/portal";
    private static readonly RemoteLocation Location = new(RemoteProvider.AzureDevOps, "contoso", "Web Team", "portal");

    private readonly FakeHttpHandler _http = new();

    private AzureDevOpsSource Source(string? token = "pat") => new(new HttpClient(_http), Location, token);

    [Fact]
    public async Task Lists_default_branch_then_branches_then_peeled_tags()
    {
        _http.On($"{Repo}?api-version", """{ "defaultBranch": "refs/heads/main" }""")
            .On($"{Repo}/refs?filter=heads/", """{ "value": [ { "name": "refs/heads/main", "objectId": "aaa" }, { "name": "refs/heads/feature", "objectId": "bbb" } ] }""")
            .On($"{Repo}/refs?filter=tags/", """{ "value": [ { "name": "refs/tags/v1", "objectId": "tagobject", "peeledObjectId": "ccc" } ] }""");

        var revisions = await Source().ListRevisionsAsync();

        Assert.Equal(
            [(RevisionKind.Head, "main", "aaa"), (RevisionKind.Branch, "feature", "bbb"), (RevisionKind.Tag, "v1", "ccc")],
            revisions.Select(r => (r.Kind, r.Key, r.Sha)));
    }

    [Fact]
    public async Task Lists_files_and_loads_content_by_commit_or_branch()
    {
        _http.On($"{Repo}/items?scopePath=/&recursionLevel=Full&versionDescriptor.version=abc&versionDescriptor.versionType=commit", """
                { "value": [ { "path": "/", "isFolder": true }, { "path": "/docs/flow.mmd" }, { "path": "/src/app.cs" } ] }
                """)
            .On($"{Repo}/items?path=/docs/flow.mmd&versionDescriptor.version=feature&versionDescriptor.versionType=branch",
                "flowchart LR\n  A --> B", contentType: "application/octet-stream");

        var files = await Source().ListDiagramFilesAsync(new Revision(RevisionKind.Commit, "abc", "abc", "abc"));
        var doc = await Source().LoadDocumentAsync(new Revision(RevisionKind.Branch, "feature", "feature"), "docs/flow.mmd");

        Assert.Equal(["docs/flow.mmd"], files.Paths);
        Assert.Equal("flowchart LR\n  A --> B", doc.Blocks[0].Text);
    }

    [Fact]
    public async Task Lists_file_history()
    {
        _http.On($"{Repo}/commits?searchCriteria.itemPath=/docs/flow.mmd", """
            { "value": [ { "commitId": "1234567890", "comment": "Add delivery", "author": { "date": "2026-11-01T10:00:00Z" } } ] }
            """);

        var history = await Source().ListFileHistoryAsync("docs/flow.mmd", new Revision(RevisionKind.Head, "main", "main"));

        Assert.Equal("1234567 Add delivery", Assert.Single(history).DisplayName);
        Assert.Contains("searchCriteria.itemVersion.versionType=branch", _http.Requests[0].RequestUri!.Query);
    }

    [Fact]
    public async Task Pull_request_diffs_from_the_common_commit()
    {
        _http.On($"{Repo}/pullrequests/42", """
                { "title": "New flow", "sourceRefName": "refs/heads/feature", "targetRefName": "refs/heads/main",
                  "lastMergeSourceCommit": { "commitId": "head0000000" }, "lastMergeTargetCommit": { "commitId": "target00000" } }
                """)
            .On($"{Repo}/diffs/commits?baseVersion=target00000", """
                { "commonCommit": "merge000000", "changes": [
                    { "item": { "path": "/docs/new.mmd" }, "changeType": "add" },
                    { "item": { "path": "/docs/flow.md" }, "changeType": "edit" },
                    { "item": { "path": "/docs/moved.mmd" }, "changeType": "rename, edit", "sourceServerItem": "/old/moved.mmd" },
                    { "item": { "path": "/old.mermaid" }, "changeType": "delete" },
                    { "item": { "path": "/docs", "isFolder": true }, "changeType": "edit" },
                    { "item": { "path": "/src/app.cs" }, "changeType": "edit" }
                ] }
                """);

        var pr = await Source().GetPullRequestAsync(42);

        Assert.Equal(("merge000000", "head0000000"), (pr.Base.Sha, pr.Head.Sha));
        Assert.Equal("https://dev.azure.com/contoso/Web%20Team/_git/portal/pullrequest/42", pr.WebUrl);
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
    public async Task Sends_only_reads_to_dev_azure_com_with_basic_auth()
    {
        _http.On($"{Repo}?api-version", """{ "defaultBranch": "refs/heads/main" }""");
        await Source("my-pat").GetRepositoryAsync();

        var request = Assert.Single(_http.Requests);
        Assert.Equal((HttpMethod.Get, "dev.azure.com"), (request.Method, request.RequestUri!.Host));
        Assert.Equal("Basic", request.Headers.Authorization!.Scheme);
        Assert.Equal(":my-pat", Encoding.UTF8.GetString(Convert.FromBase64String(request.Headers.Authorization.Parameter!)));
    }

    [Theory]
    [InlineData(HttpStatusCode.NonAuthoritativeInformation, "text/html", RemoteSourceError.Unauthorized)]
    [InlineData(HttpStatusCode.Unauthorized, "application/json", RemoteSourceError.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound, "application/json", RemoteSourceError.NotFound)]
    [InlineData(HttpStatusCode.TooManyRequests, "application/json", RemoteSourceError.RateLimited)]
    public async Task Maps_errors_including_the_sign_in_page_for_a_bad_token(HttpStatusCode status, string contentType, RemoteSourceError expected)
    {
        _http.On($"{Repo}?api-version", "<html>Sign in</html>", status, contentType);

        var ex = await Assert.ThrowsAsync<RemoteSourceException>(() => Source("my-pat").GetRepositoryAsync());

        Assert.Equal(expected, ex.Error);
        Assert.DoesNotContain("my-pat", ex.Message);
    }
}
