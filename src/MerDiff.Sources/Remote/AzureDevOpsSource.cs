using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using MerDiff.Sources.Git;

namespace MerDiff.Sources.Remote;

/// <summary>
/// Reads an Azure DevOps Git repository through the REST API (<c>dev.azure.com</c>), read only.
/// Use a personal access token with the <em>Code (Read)</em> scope; public projects also work without one.
/// </summary>
public sealed class AzureDevOpsSource : IRemoteSource
{
    private const string Provider = "Azure DevOps";
    private const string ApiVersion = "api-version=7.1";

    private readonly HttpClient _http;
    private readonly string? _token;
    private readonly string _repoUrl;

    /// <summary>Creates a source for an Azure DevOps repository.</summary>
    /// <param name="http">The HTTP client to send requests with.</param>
    /// <param name="location">The repository. Must be an Azure DevOps location.</param>
    /// <param name="token">A personal access token with Code (Read), or null for public projects.</param>
    /// <exception cref="ArgumentException"><paramref name="location"/> isn't on Azure DevOps.</exception>
    public AzureDevOpsSource(HttpClient http, RemoteLocation location, string? token)
    {
        if (location.Provider != RemoteProvider.AzureDevOps || location.Project is null)
        {
            throw new ArgumentException("Not an Azure DevOps location.", nameof(location));
        }

        _http = http;
        _token = string.IsNullOrWhiteSpace(token) ? null : token.Trim();
        Location = location;
        _repoUrl = $"https://dev.azure.com/{Uri.EscapeDataString(location.Owner)}/{Uri.EscapeDataString(location.Project)}" +
                   $"/_apis/git/repositories/{Uri.EscapeDataString(location.Repository)}";
    }

    /// <inheritdoc />
    public RemoteLocation Location { get; }

    /// <inheritdoc />
    public async Task<RemoteRepository> GetRepositoryAsync(CancellationToken cancellationToken = default)
    {
        using var json = await GetJsonAsync($"{_repoUrl}?{ApiVersion}", cancellationToken).ConfigureAwait(false);
        var root = json.RootElement;
        var defaultBranch = root.TryGetProperty("defaultBranch", out var b) ? ShortName(b.GetString() ?? "") : "main";
        return new RemoteRepository(Location.DisplayName, defaultBranch, Location.WebUrl);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Revision>> ListRevisionsAsync(CancellationToken cancellationToken = default)
    {
        var repository = await GetRepositoryAsync(cancellationToken).ConfigureAwait(false);
        var branches = await ListRefsAsync("heads/", peel: false, cancellationToken).ConfigureAwait(false);
        var tags = await ListRefsAsync("tags/", peel: true, cancellationToken).ConfigureAwait(false);

        var result = new List<Revision>
        {
            new(RevisionKind.Head, repository.DefaultBranch, $"{repository.DefaultBranch} (default branch)",
                branches.FirstOrDefault(b => b.Name == repository.DefaultBranch).Sha),
        };
        result.AddRange(branches.Where(b => b.Name != repository.DefaultBranch)
            .OrderBy(b => b.Name, StringComparer.Ordinal)
            .Select(b => new Revision(RevisionKind.Branch, b.Name, b.Name, b.Sha)));
        result.AddRange(tags.Select(t => new Revision(RevisionKind.Tag, t.Name, t.Name, t.Sha)));
        return result;
    }

    /// <inheritdoc />
    public async Task<RemoteFileList> ListDiagramFilesAsync(Revision revision, CancellationToken cancellationToken = default)
    {
        using var json = await GetJsonAsync($"{_repoUrl}/items?scopePath=%2F&recursionLevel=Full&{Version(revision)}&{ApiVersion}", cancellationToken)
            .ConfigureAwait(false);
        var paths = json.RootElement.GetProperty("value").EnumerateArray()
            .Where(e => !(e.TryGetProperty("isFolder", out var f) && f.GetBoolean()))
            .Select(e => e.GetProperty("path").GetString()!.TrimStart('/'))
            .Where(DiagramDocumentLoader.IsSupported)
            .Order(StringComparer.Ordinal)
            .ToList();
        return new RemoteFileList(paths, Truncated: false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Revision>> ListFileHistoryAsync(string path, Revision from, int limit = 50, CancellationToken cancellationToken = default)
    {
        var (version, type) = VersionParts(from);
        var url = $"{_repoUrl}/commits?searchCriteria.itemPath={Uri.EscapeDataString("/" + path)}" +
                  $"&searchCriteria.itemVersion.version={Uri.EscapeDataString(version)}&searchCriteria.itemVersion.versionType={type}" +
                  $"&searchCriteria.$top={Math.Clamp(limit, 1, 1000)}&{ApiVersion}";
        using var json = await GetJsonAsync(url, cancellationToken).ConfigureAwait(false);
        return json.RootElement.GetProperty("value").EnumerateArray()
            .Select(c =>
            {
                var when = c.TryGetProperty("author", out var a) && a.TryGetProperty("date", out var d) ? d.GetDateTimeOffset() : (DateTimeOffset?)null;
                return RemoteHttp.CommitRevision(c.GetProperty("commitId").GetString()!, c.TryGetProperty("comment", out var m) ? m.GetString() ?? "" : "", when);
            })
            .ToList();
    }

    /// <inheritdoc />
    public async Task<DiagramDocument> LoadDocumentAsync(Revision revision, string path, CancellationToken cancellationToken = default)
    {
        var url = $"{_repoUrl}/items?path={Uri.EscapeDataString("/" + path)}&{Version(revision)}&$format=octetStream&download=false&{ApiVersion}";
        using var request = Request(url, "application/octet-stream");
        using var response = await RemoteHttp.SendAsync(_http, request, Provider, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new RemoteSourceException(RemoteSourceError.NotFound, $"'{path}' doesn't exist in '{revision.DisplayName}'.");
        }

        EnsureSuccess(response);
        var bytes = await RemoteHttp.ReadLimitedAsync(response, path, DiagramDocumentLoader.DefaultMaxBytes, cancellationToken).ConfigureAwait(false);
        return await RemoteHttp.ToDocumentAsync(bytes, path, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<PullRequest> GetPullRequestAsync(int number, CancellationToken cancellationToken = default)
    {
        string title, source, target, sourceRef, targetRef;
        using (var json = await GetJsonAsync($"{_repoUrl}/pullrequests/{number}?{ApiVersion}", cancellationToken).ConfigureAwait(false))
        {
            var pr = json.RootElement;
            title = pr.GetProperty("title").GetString() ?? "";
            source = pr.GetProperty("lastMergeSourceCommit").GetProperty("commitId").GetString()!;
            target = pr.GetProperty("lastMergeTargetCommit").GetProperty("commitId").GetString()!;
            sourceRef = ShortName(pr.GetProperty("sourceRefName").GetString() ?? "source");
            targetRef = ShortName(pr.GetProperty("targetRefName").GetString() ?? "target");
        }

        // diffCommonCommit=true diffs from the merge base, which the response reports as commonCommit.
        var url = $"{_repoUrl}/diffs/commits?baseVersion={target}&baseVersionType=commit&targetVersion={source}&targetVersionType=commit" +
                  $"&diffCommonCommit=true&$top=2000&{ApiVersion}";
        using var diff = await GetJsonAsync(url, cancellationToken).ConfigureAwait(false);
        var root = diff.RootElement;
        var mergeBase = root.TryGetProperty("commonCommit", out var common) ? common.GetString() ?? target : target;

        var changes = new List<DiagramFileChange>();
        foreach (var change in root.GetProperty("changes").EnumerateArray())
        {
            var item = change.GetProperty("item");
            if (item.TryGetProperty("isFolder", out var folder) && folder.GetBoolean())
            {
                continue;
            }

            var path = item.GetProperty("path").GetString()!.TrimStart('/');
            var kind = change.GetProperty("changeType").GetString() ?? "";
            var oldPath = change.TryGetProperty("sourceServerItem", out var s) ? s.GetString()?.TrimStart('/') : null;
            DiagramFileChange c = kind.Contains("add", StringComparison.OrdinalIgnoreCase) ? new(FileChangeStatus.Added, null, path)
                : kind.Contains("delete", StringComparison.OrdinalIgnoreCase) ? new(FileChangeStatus.Deleted, path, null)
                : kind.Contains("rename", StringComparison.OrdinalIgnoreCase) ? new(FileChangeStatus.Renamed, oldPath ?? path, path)
                : new(FileChangeStatus.Modified, path, path);

            if ((c.OldPath is { } o && DiagramDocumentLoader.IsSupported(o)) || (c.NewPath is { } n && DiagramDocumentLoader.IsSupported(n)))
            {
                changes.Add(c);
            }
        }

        return new PullRequest(
            number,
            title,
            $"{Location.WebUrl}/pullrequest/{number}",
            new Revision(RevisionKind.Commit, mergeBase, $"{targetRef} at merge base ({mergeBase[..7]})", mergeBase),
            new Revision(RevisionKind.Commit, source, $"{sourceRef} ({source[..7]})", source),
            changes.OrderBy(c => c.Path, StringComparer.Ordinal).ToList());
    }

    private static string ShortName(string refName) =>
        refName.StartsWith("refs/heads/", StringComparison.Ordinal) ? refName["refs/heads/".Length..]
        : refName.StartsWith("refs/tags/", StringComparison.Ordinal) ? refName["refs/tags/".Length..]
        : refName;

    /// <summary>A commit SHA when known, otherwise the branch or tag name with its type.</summary>
    private static (string Version, string Type) VersionParts(Revision revision) =>
        revision.Sha is { } sha ? (sha, "commit")
        : revision.Kind == RevisionKind.Tag ? (revision.Key, "tag")
        : (revision.Key, revision.Kind == RevisionKind.Commit ? "commit" : "branch");

    private static string Version(Revision revision)
    {
        var (version, type) = VersionParts(revision);
        return $"versionDescriptor.version={Uri.EscapeDataString(version)}&versionDescriptor.versionType={type}";
    }

    private async Task<List<(string Name, string? Sha)>> ListRefsAsync(string filter, bool peel, CancellationToken cancellationToken)
    {
        using var json = await GetJsonAsync($"{_repoUrl}/refs?filter={Uri.EscapeDataString(filter)}{(peel ? "&peelTags=true" : "")}&{ApiVersion}", cancellationToken)
            .ConfigureAwait(false);
        return json.RootElement.GetProperty("value").EnumerateArray()
            .Select(r => (
                ShortName(r.GetProperty("name").GetString()!),
                r.TryGetProperty("peeledObjectId", out var peeled) && peeled.GetString() is { Length: > 0 } p ? p : r.GetProperty("objectId").GetString()))
            .ToList();
    }

    private HttpRequestMessage Request(string url, string accept = "application/json")
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(accept));
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue(RemoteHttp.UserAgent, "1.0"));
        if (_token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(":" + _token)));
        }

        return request;
    }

    private async Task<JsonDocument> GetJsonAsync(string url, CancellationToken cancellationToken)
    {
        using var request = Request(url);
        using var response = await RemoteHttp.SendAsync(_http, request, Provider, cancellationToken).ConfigureAwait(false);
        EnsureSuccess(response);
        return await RemoteHttp.ReadJsonAsync(response, Provider, cancellationToken).ConfigureAwait(false);
    }

    private void EnsureSuccess(HttpResponseMessage response)
    {
        // A rejected token gets 203 with a sign-in page (HTML) instead of 401.
        var isSignInPage = response.StatusCode == HttpStatusCode.NonAuthoritativeInformation
                           || response.Content.Headers.ContentType?.MediaType == "text/html";
        if (isSignInPage)
        {
            throw new RemoteSourceException(RemoteSourceError.Unauthorized, _token is null
                ? "Azure DevOps needs a personal access token with the Code (Read) scope for this repository."
                : "Azure DevOps rejected the token. Check that it hasn't expired and has the Code (Read) scope.");
        }

        if (response.IsSuccessStatusCode)
        {
            return;
        }

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            throw new RemoteSourceException(RemoteSourceError.RateLimited, "Azure DevOps is limiting requests. Try again shortly.");
        }

        throw RemoteHttp.Failure(response.StatusCode, Provider,
            "Azure DevOps couldn't find that. Check the organization, project, repository and number, and that the token can see them.");
    }
}
