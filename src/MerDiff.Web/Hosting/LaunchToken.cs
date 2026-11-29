using System.Security.Cryptography;
using System.Text;

namespace MerDiff.Web.Hosting;

/// <summary>
/// A random key made each time MerDiff starts. The link MerDiff prints and opens carries it, so
/// only someone holding that link (normally the person who started MerDiff) can use the app.
/// </summary>
public sealed class LaunchToken
{
    /// <summary>The query-string parameter that carries the key in the launch link.</summary>
    public const string QueryName = "key";

    /// <summary>The cookie the key is moved to after the first request.</summary>
    public const string CookieName = "merdiff-key";

    private readonly byte[] _bytes;

    /// <summary>Creates a token.</summary>
    /// <param name="value">The key; use <see cref="Create"/> for a random one.</param>
    /// <param name="required">False to turn the check off (used in Development).</param>
    public LaunchToken(string value, bool required)
    {
        Value = value;
        Required = required;
        _bytes = Encoding.UTF8.GetBytes(value);
    }

    /// <summary>The key.</summary>
    public string Value { get; }

    /// <summary>Whether requests must present the key.</summary>
    public bool Required { get; }

    /// <summary>Creates a token with a random 256-bit key.</summary>
    /// <param name="required">Whether requests must present it.</param>
    /// <returns>The token.</returns>
    public static LaunchToken Create(bool required) =>
        new(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_'), required);

    /// <summary>Checks a presented key in constant time.</summary>
    /// <param name="candidate">The key from a request, or null.</param>
    /// <returns>True when it matches.</returns>
    public bool Matches(string? candidate) =>
        candidate is not null && CryptographicOperations.FixedTimeEquals(_bytes, Encoding.UTF8.GetBytes(candidate));
}
