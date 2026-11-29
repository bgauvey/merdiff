using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using MerDiff.Sources.Git;

namespace MerDiff.Sources.Remote;

/// <summary>
/// Reads a GitHub repository through the REST API (<c>api.github.com</c>), read only. Works without
/// a token for public repositories (at GitHub's lower anonymous rate limit). For private ones, use a
/// fine-grained token with read-only <em>Contents</em>, <em>Metadata</em> and <em>Pull requests</em>.
/// </summary>
public sealed class GitHubSource : IRemoteSource
{
    private const string Provider = "GitHub";
    private const string ApiBase = "https://api.github.com/";
    private const int PageSize = 100;
    private const int MaxPages = 10;

    private readonly HttpClient _http;
    private readonly string? _token;
    private readonly string _repoPath;

    /// <summary>Creates a source for a GitHub repository.</summary>
    /// <param name="http">The HTTP client to send requests with.</param>
    /// <param name="location">The repository. Must be a GitHub location.</param>
    /// <param name="token">A read-only token, or null for anonymous access to public repositories.</param>
    /// <exception cref="ArgumentException"><paramref name="location"/> isn't on GitHub.</exception>
    public GitHubSource(HttpClient http, RemoteLocation location, string? token)
    {
        if (location.Provider != RemoteProvider.GitHub)
        {
            throw new ArgumentException("Not a GitHub location.", nameof(location));
        }

        _http = http;
        _token = string.IsNullOrWhiteSpace(token) ? null : token.Trim();
        Location = location;
        _repoPath = $"repos/{Uri.EscapeDataString(location.Owner)}/{Uri.EscapeDataString(location.Repository)}";
    }

    /// <inheritdoc />
    public RemoteLocation Location { get; }

    /// <inheritdoc />
    public async Task<RemoteRepository> GetRepositoryAsync(CancellationToken cancellationToken = default)
    {
        using var json = await GetJsonAsync(_repoPath, cancellationToken).ConfigureAwait(false);
        var root = json.RootElement;
        return new RemoteRepository(
            root.GetProperty("full_name").GetString() ?? Location.DisplayName,
            root.GetProperty("default_branch").GetString() ?? "main",
            root.GetProperty("html_url").GetString() ?? Location.WebUrl);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Revision>> ListRevisionsAsync(CancellationToken cancellationToken = default)
    {
        var repository = await GetRepositoryAsync(cancellationToken).ConfigureAwait(false);
        var branches = await GetPagedAsync($"{_repoPath}/branches", cancellationToken).ConfigureAwait(false);
        var tags = await GetPagedAsync($"{_repoPath}/tags", cancellationToken).ConfigureAwait(false);

        var result = new List<Revision>();
        string? ShaOf(JsonElement e) => e.GetProperty("commit").GetProperty("sha").GetString();

        var defaultBranch = branches.FirstOrDefault(b => b.GetProperty("name").GetString() == repository.DefaultBranch);
        result.Add(new Revision(
            RevisionKind.Head, repository.DefaultBranch, $"{repository.DefaultBranch} (default branch)",
            defaultBranch.ValueKind == JsonValueKind.Object ? ShaOf(defaultBranch) : null));

        result.AddRange(branches
            .Select(b => (Name: b.GetProperty("name").GetString()!, Sha: ShaOf(b)))
            .Where(b => b.Name != repository.DefaultBranch)
            .OrderBy(b => b.Name, StringComparer.Ordinal)
            .Select(b => new Revision(RevisionKind.Branch, b.Name, b.Name, b.Sha)));
        result.AddRange(tags
            .Select(t => new Revision(RevisionKind.Tag, t.GetProperty("name").GetString()!, t.GetProperty("name").GetString()!, ShaOf(t))));
        return result;
    }

    /// <inheritdoc />
    public async Task<RemoteFileList> ListDiagramFilesAsync(Revision revision, CancellationToken cancellationToken = default)
    {
        using var json = await GetJsonAsync($"{_repoPath}/git/trees/{Uri.EscapeDataString(RefOf(revision))}?recursive=1", cancellationToken)
            .ConfigureAwait(false);
        var root = json.RootElement;
        var paths = root.GetProperty("tree").EnumerateArray()
            .Where(e => e.GetProperty("type").GetString() == "blob")
            .Select(e => e.GetProperty("path").GetString()!)
            .Where(DiagramDocumentLoader.IsSupported)
            .Order(StringComparer.Ordinal)
            .ToList();
        return new RemoteFileList(paths, root.TryGetProperty("truncated", out var t) && t.GetBoolean());
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Revision>> ListFileHistoryAsync(string path, Revision from, int limit = 50, CancellationToken cancellationToken = default)
    {
        var query = $"{_repoPath}/commits?path={Uri.EscapeDataString(path)}&sha={Uri.EscapeDataString(RefOf(from))}&per_page={Math.Clamp(limit, 1, PageSize)}";
        using var json = await GetJsonAsync(query, cancellationToken).ConfigureAwait(false);
        return json.RootElement.EnumerateArray()
            .Select(c =>
            {
                var commit = c.GetProperty("commit");
                var date = commit.GetProperty("author").TryGetProperty("date", out var d) && d.ValueKind == JsonValueKind.String
                    ? d.GetDateTimeOffset()
                    : (DateTimeOffset?)null;
                return RemoteHttp.CommitRevision(c.GetProperty("sha").GetString()!, commit.GetProperty("message").GetString() ?? "", date);
            })
            .ToList();
    }

    /// <inheritdoc />
    public async Task<DiagramDocument> LoadDocumentAsync(Revision revision, string path, CancellationToken cancellationToken = default)
    {
        var encodedPath = string.Join('/', path.Split('/').Select(Uri.EscapeDataString));
        using var request = Request($"{_repoPath}/contents/{encodedPath}?ref={Uri.EscapeDataString(RefOf(revision))}", "application/vnd.github.raw");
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
        string title, webUrl, baseSha, headSha, baseRef, headRef;
        using (var json = await GetJsonAsync($"{_repoPath}/pulls/{number}", cancellationToken).ConfigureAwait(false))
        {
            var pr = json.RootElement;
            title = pr.GetProperty("title").GetString() ?? "";
            webUrl = pr.GetProperty("html_url").GetString() ?? "";
            baseSha = pr.GetProperty("base").GetProperty("sha").GetString()!;
            baseRef = pr.GetProperty("base").GetProperty("ref").GetString() ?? "base";
            headSha = pr.GetProperty("head").GetProperty("sha").GetString()!;
            headRef = pr.GetProperty("head").GetProperty("ref").GetString() ?? "head";
        }

        // GitHub's "files changed" are relative to the merge base, not the base branch's current tip.
        var mergeBase = baseSha;
        try
        {
            using var compare = await GetJsonAsync($"{_repoPath}/compare/{baseSha}...{headSha}", cancellationToken).ConfigureAwait(false);
            mergeBase = compare.RootElement.GetProperty("merge_base_commit").GetProperty("sha").GetString() ?? baseSha;
        }
        catch (RemoteSourceException ex) when (ex.Error == RemoteSourceError.NotFound)
        {
            // Fall back to the base branch tip when the comparison isn't available.
        }

        var changes = new List<DiagramFileChange>();
        foreach (var file in await GetPagedAsync($"{_repoPath}/pulls/{number}/files", cancellationToken).ConfigureAwait(false))
        {
            var path = file.GetProperty("filename").GetString()!;
            var previous = file.TryGetProperty("previous_filename", out var p) ? p.GetString() : null;
            DiagramFileChange change = file.GetProperty("status").GetString() switch
            {
                "added" or "copied" => new(FileChangeStatus.Added, null, path),
                "removed" => new(FileChangeStatus.Deleted, path, null),
                "renamed" => new(FileChangeStatus.Renamed, previous ?? path, path),
                _ => new(FileChangeStatus.Modified, path, path),
            };

            if ((change.OldPath is { } o && DiagramDocumentLoader.IsSupported(o)) || (change.NewPath is { } n && DiagramDocumentLoader.IsSupported(n)))
            {
                changes.Add(change);
            }
        }

        return new PullRequest(
            number,
            title,
            webUrl,
            new Revision(RevisionKind.Commit, mergeBase, $"{baseRef} at merge base ({mergeBase[..7]})", mergeBase),
            new Revision(RevisionKind.Commit, headSha, $"{headRef} ({headSha[..7]})", headSha),
            changes.OrderBy(c => c.Path, StringComparer.Ordinal).ToList());
    }

    private static string RefOf(Revision revision) => revision.Sha ?? revision.Key;

    private HttpRequestMessage Request(string relative, string accept = "application/vnd.github+json")
    {
        var request = new HttpRequestMessage(HttpMethod.Get, ApiBase + relative);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(accept));
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue(RemoteHttp.UserAgent, "1.0"));
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        if (_token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        }

        return request;
    }

    private async Task<JsonDocument> GetJsonAsync(string relative, CancellationToken cancellationToken)
    {
        using var request = Request(relative);
        using var response = await RemoteHttp.SendAsync(_http, request, Provider, cancellationToken).ConfigureAwait(false);
        EnsureSuccess(response);
        return await RemoteHttp.ReadJsonAsync(response, Provider, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Reads up to <see cref="MaxPages"/> pages of a list endpoint.</summary>
    private async Task<List<JsonElement>> GetPagedAsync(string relative, CancellationToken cancellationToken)
    {
        var all = new List<JsonElement>();
        for (var page = 1; page <= MaxPages; page++)
        {
            using var json = await GetJsonAsync($"{relative}?per_page={PageSize}&page={page}", cancellationToken).ConfigureAwait(false);
            var items = json.RootElement.EnumerateArray().Select(e => e.Clone()).ToList();
            all.AddRange(items);
            if (items.Count < PageSize)
            {
                break;
            }
        }

        return all;
    }

    private void EnsureSuccess(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests
            && response.Headers.TryGetValues("x-ratelimit-remaining", out var remaining) && remaining.FirstOrDefault() == "0")
        {
            var reset = response.Headers.TryGetValues("x-ratelimit-reset", out var r) && long.TryParse(r.FirstOrDefault(), out var seconds)
                ? $" It resets at {DateTimeOffset.FromUnixTimeSeconds(seconds).ToLocalTime():t}."
                : "";
            var hint = _token is null ? " Adding a token raises the limit." : "";
            throw new RemoteSourceException(RemoteSourceError.RateLimited, $"GitHub's rate limit was reached.{reset}{hint}");
        }

        throw RemoteHttp.Failure(response.StatusCode, Provider, _token is null
            ? "GitHub couldn't find that. If the repository is private, add a token with read access."
            : "GitHub couldn't find that, or the token can't see it.");
    }
}
