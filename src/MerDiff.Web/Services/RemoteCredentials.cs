using MerDiff.Sources.Remote;

namespace MerDiff.Web.Services;

/// <summary>
/// Holds remote tokens in memory for one browser session (one Blazor circuit). Tokens are never
/// written to disk or logged, and are gone when the tab closes.
/// </summary>
public sealed class RemoteCredentials
{
    private readonly Dictionary<string, string> _tokens = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Returns the token remembered for a location's provider (and Azure DevOps organization), or null.</summary>
    /// <param name="location">The repository location.</param>
    /// <returns>The token, or null.</returns>
    public string? Get(RemoteLocation location) => _tokens.GetValueOrDefault(Key(location));

    /// <summary>Remembers a token for this session, or forgets it when <paramref name="token"/> is empty.</summary>
    /// <param name="location">The repository location.</param>
    /// <param name="token">The token, or null or empty to forget it.</param>
    public void Set(RemoteLocation location, string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            _tokens.Remove(Key(location));
        }
        else
        {
            _tokens[Key(location)] = token.Trim();
        }
    }

    private static string Key(RemoteLocation location) =>
        location.Provider == RemoteProvider.GitHub ? "github" : $"azuredevops/{location.Owner}";
}
