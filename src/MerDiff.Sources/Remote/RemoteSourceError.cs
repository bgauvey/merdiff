namespace MerDiff.Sources.Remote;

/// <summary>Why a remote request failed.</summary>
public enum RemoteSourceError
{
    /// <summary>The token is missing, wrong or expired.</summary>
    Unauthorized,

    /// <summary>The token doesn't grant access to this repository.</summary>
    Forbidden,

    /// <summary>The repository, pull request, revision or file doesn't exist, or is private and needs a token.</summary>
    NotFound,

    /// <summary>The provider's rate limit was reached.</summary>
    RateLimited,

    /// <summary>The provider couldn't be reached or returned an unexpected error.</summary>
    Unavailable,
}
