using System.Text.RegularExpressions;

namespace MerDiff.Core.Text;

/// <summary>Normalizes labels and style text so formatting-only differences don't count as changes.</summary>
internal static partial class TextNormalizer
{
    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    /// <summary>
    /// Trims, removes surrounding quotes and markdown-string backticks, and collapses runs of
    /// whitespace, so <c>A[ "Login  page" ]</c> and <c>A[Login page]</c> compare equal.
    /// </summary>
    /// <param name="raw">The label as written in the source.</param>
    /// <returns>The normalized label.</returns>
    public static string Label(string raw)
    {
        var s = raw.Trim();
        if (s.Length >= 2 && s[0] == '"' && s[^1] == '"')
        {
            s = s[1..^1].Trim();
        }

        if (s.Length >= 2 && s[0] == '`' && s[^1] == '`')
        {
            s = s[1..^1].Trim();
        }

        return CollapseWhitespace(s);
    }

    /// <summary>Trims and collapses runs of whitespace to single spaces.</summary>
    /// <param name="s">The text to normalize.</param>
    /// <returns>The normalized text.</returns>
    public static string CollapseWhitespace(string s) => Whitespace().Replace(s.Trim(), " ");

    /// <summary>
    /// Normalizes a CSS-like style list (<c>fill:#f9f, stroke : red</c>) so property order,
    /// spacing and key case don't matter. Later values for the same key win.
    /// </summary>
    /// <param name="raw">Comma-separated <c>key:value</c> pairs.</param>
    /// <returns>The pairs sorted by key and joined with commas.</returns>
    public static string Style(string raw)
    {
        var props = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var bare = new List<string>();
        foreach (var part in raw.Split(','))
        {
            var p = part.Trim().TrimEnd(';').Trim();
            if (p.Length == 0)
            {
                continue;
            }

            var colon = p.IndexOf(':');
            if (colon < 0)
            {
                bare.Add(CollapseWhitespace(p));
                continue;
            }

            props[p[..colon].Trim().ToLowerInvariant()] = CollapseWhitespace(p[(colon + 1)..]);
        }

        return string.Join(",", props.Select(kv => $"{kv.Key}:{kv.Value}").Concat(bare));
    }

    /// <summary>Merges new style text into existing normalized style text.</summary>
    /// <param name="existing">Already-normalized style text, or empty.</param>
    /// <param name="added">Raw style text to merge in; its values win.</param>
    /// <returns>The normalized, merged style text.</returns>
    public static string MergeStyle(string existing, string added) =>
        existing.Length == 0 ? Style(added) : Style(existing + "," + added);
}
