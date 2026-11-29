using Microsoft.AspNetCore.WebUtilities;

namespace MerDiff.Web.Hosting;

/// <summary>Builds the link MerDiff prints and opens when it starts.</summary>
public static class LaunchUrl
{
    /// <summary>Builds the launch link.</summary>
    /// <param name="serverAddress">An address the server listens on, such as <c>http://127.0.0.1:53211</c>.</param>
    /// <param name="page">The page to open, such as <c>repo</c>, or empty for the start page.</param>
    /// <param name="token">This launch's key, or null when no key is required.</param>
    /// <returns>The link, such as <c>http://127.0.0.1:53211/repo?key=…</c>.</returns>
    public static string Build(string serverAddress, string page, LaunchToken? token)
    {
        var url = $"{serverAddress.TrimEnd('/')}/{page.TrimStart('/')}";
        return token is { Required: true } ? QueryHelpers.AddQueryString(url, LaunchToken.QueryName, token.Value) : url;
    }

    /// <summary>
    /// Picks the address to show: the first loopback http address, with wildcard hosts replaced by
    /// <c>127.0.0.1</c> so the link can be opened.
    /// </summary>
    /// <param name="addresses">The server's listening addresses.</param>
    /// <returns>The address, or null when there is none.</returns>
    public static string? PickAddress(IEnumerable<string> addresses)
    {
        var list = addresses.Select(a => a.Replace("://[::]", "://127.0.0.1").Replace("://0.0.0.0", "://127.0.0.1").Replace("://+", "://127.0.0.1").Replace("://*", "://127.0.0.1"))
            .ToList();
        return list.FirstOrDefault(a => a.StartsWith("http://127.0.0.1", StringComparison.Ordinal) || a.StartsWith("http://localhost", StringComparison.Ordinal))
               ?? list.FirstOrDefault();
    }
}
