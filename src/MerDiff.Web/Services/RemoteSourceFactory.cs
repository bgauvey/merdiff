using MerDiff.Sources.Remote;

namespace MerDiff.Web.Services;

/// <summary>Creates read-only remote sources with HTTP clients from <see cref="IHttpClientFactory"/>.</summary>
public sealed class RemoteSourceFactory
{
    /// <summary>The name of the HTTP client used for remote providers.</summary>
    public const string HttpClientName = "MerDiff.Remote";

    private readonly IHttpClientFactory _clients;

    /// <summary>Creates the factory.</summary>
    /// <param name="clients">The HTTP client factory.</param>
    public RemoteSourceFactory(IHttpClientFactory clients) => _clients = clients;

    /// <summary>Creates a source for a repository.</summary>
    /// <param name="location">The repository.</param>
    /// <param name="token">A read-only token, or null for public repositories.</param>
    /// <returns>The source.</returns>
    public IRemoteSource Create(RemoteLocation location, string? token)
    {
        var http = _clients.CreateClient(HttpClientName);
        return location.Provider switch
        {
            RemoteProvider.GitHub => new GitHubSource(http, location, token),
            _ => new AzureDevOpsSource(http, location, token),
        };
    }
}
