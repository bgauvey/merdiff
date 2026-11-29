using System.Text.RegularExpressions;

namespace MerDiff.Sources.Remote;

/// <summary>
/// Reads repository, pull request and file links for GitHub and Azure DevOps. Only the providers'
/// own hosts are accepted, so a token can never be sent to another server.
/// </summary>
/// <remarks>
/// GitHub: <c>owner/repo</c>, <c>https://github.com/owner/repo</c>, <c>…/pull/12</c>,
/// <c>…/blob/main/docs/a.md</c>. Azure DevOps: <c>https://dev.azure.com/org/project/_git/repo</c>,
/// <c>https://org.visualstudio.com/[DefaultCollection/]project/_git/repo</c>, <c>…/pullrequest/12</c>,
/// and <c>?path=/docs/a.md</c>.
/// </remarks>
public static partial class RemoteLocationParser
{
    [GeneratedRegex(@"^(?<owner>[A-Za-z0-9](?:[A-Za-z0-9-]{0,38}))/(?<repo>[A-Za-z0-9._-]+)$")]
    private static partial Regex GitHubShorthand();

    [GeneratedRegex(@"^[A-Za-z0-9._-]+$")]
    private static partial Regex SafeSegment();

    /// <summary>Parses a repository, pull request or file link.</summary>
    /// <param name="input">The link, or <c>owner/repo</c> for GitHub.</param>
    /// <param name="location">The parsed location, when successful.</param>
    /// <param name="error">Why the input isn't usable, when unsuccessful.</param>
    /// <returns>True when the input is a supported link.</returns>
    public static bool TryParse(string input, out RemoteLocation location, out string error)
    {
        location = null!;
        error = "";
        var text = input.Trim();

        if (GitHubShorthand().Match(text) is { Success: true } shorthand)
        {
            location = new RemoteLocation(RemoteProvider.GitHub, shorthand.Groups["owner"].Value, null, TrimGit(shorthand.Groups["repo"].Value));
            return true;
        }

        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            error = "Enter an https link to a GitHub or Azure DevOps repository or pull request, or owner/repo for GitHub.";
            return false;
        }

        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Uri.UnescapeDataString).ToArray();
        var host = uri.Host.ToLowerInvariant();

        if (host is "github.com" or "www.github.com")
        {
            return TryGitHub(segments, out location, out error);
        }

        if (host == "dev.azure.com")
        {
            return TryAzureDevOps(segments.FirstOrDefault(), segments.Skip(1).ToArray(), uri, out location, out error);
        }

        if (host.EndsWith(".visualstudio.com", StringComparison.Ordinal))
        {
            var rest = segments.Length > 0 && segments[0].Equals("DefaultCollection", StringComparison.OrdinalIgnoreCase) ? segments[1..] : segments;
            return TryAzureDevOps(host[..host.IndexOf('.')], rest, uri, out location, out error);
        }

        error = $"'{uri.Host}' isn't supported. MerDiff reads from github.com and Azure DevOps (dev.azure.com).";
        return false;
    }

    private static bool TryGitHub(string[] s, out RemoteLocation location, out string error)
    {
        location = null!;
        if (s.Length < 2 || !SafeSegment().IsMatch(s[0]) || !SafeSegment().IsMatch(s[1]))
        {
            error = "A GitHub link needs an owner and a repository, such as https://github.com/owner/repo.";
            return false;
        }

        location = new RemoteLocation(RemoteProvider.GitHub, s[0], null, TrimGit(s[1]));
        if (s.Length >= 4 && s[2] == "pull")
        {
            if (!int.TryParse(s[3], out var number) || number <= 0)
            {
                error = $"'{s[3]}' isn't a pull request number.";
                return false;
            }

            location = location with { PullRequest = number };
        }
        else if (s.Length >= 5 && s[2] == "blob")
        {
            location = location with { Ref = s[3], Path = string.Join('/', s[4..]) };
        }

        error = "";
        return true;
    }

    private static bool TryAzureDevOps(string? organization, string[] s, Uri uri, out RemoteLocation location, out string error)
    {
        location = null!;
        var git = Array.IndexOf(s, "_git");
        if (organization is null || git != 1 || s.Length < 3)
        {
            error = "An Azure DevOps link needs an organization, project and repository, such as https://dev.azure.com/org/project/_git/repo.";
            return false;
        }

        location = new RemoteLocation(RemoteProvider.AzureDevOps, organization, s[0], s[2]);
        if (s.Length >= 5 && s[3].Equals("pullrequest", StringComparison.OrdinalIgnoreCase))
        {
            if (!int.TryParse(s[4], out var id) || id <= 0)
            {
                error = $"'{s[4]}' isn't a pull request number.";
                return false;
            }

            location = location with { PullRequest = id };
        }
        else if (QueryValue(uri, "path") is { Length: > 0 } path)
        {
            location = location with { Path = path.TrimStart('/'), Ref = QueryValue(uri, "version") is { } v && v.Length > 2 ? v[2..] : null };
        }

        error = "";
        return true;
    }

    private static string? QueryValue(Uri uri, string name) =>
        uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Split('=', 2))
            .Where(p => p[0].Equals(name, StringComparison.OrdinalIgnoreCase) && p.Length == 2)
            .Select(p => Uri.UnescapeDataString(p[1].Replace('+', ' ')))
            .FirstOrDefault();

    private static string TrimGit(string repo) => repo.EndsWith(".git", StringComparison.OrdinalIgnoreCase) ? repo[..^4] : repo;
}
