namespace MerDiff.Core.Text;

/// <summary>
/// A plain line-by-line text diff, shown when two diagrams can't be compared semantically.
/// </summary>
/// <remarks>
/// Common leading and trailing lines are matched first; the remaining middle section is aligned by
/// longest common subsequence. When that middle section is too large to align cheaply, it is shown
/// as all removed followed by all added, which is still correct, just less tidy.
/// </remarks>
public static class LineDiff
{
    /// <summary>The largest (old lines × new lines) middle section aligned line by line.</summary>
    public const int MaxAlignedCells = 4_000_000;

    /// <summary>Compares two texts line by line.</summary>
    /// <param name="oldText">The old text.</param>
    /// <param name="newText">The new text.</param>
    /// <returns>Every line of both texts in display order, each marked same, removed or added.</returns>
    public static IReadOnlyList<LineDiffEntry> Compute(string oldText, string newText)
    {
        var a = SplitLines(oldText);
        var b = SplitLines(newText);

        var prefix = 0;
        while (prefix < a.Length && prefix < b.Length && a[prefix] == b[prefix])
        {
            prefix++;
        }

        var suffix = 0;
        while (suffix < a.Length - prefix && suffix < b.Length - prefix && a[^(suffix + 1)] == b[^(suffix + 1)])
        {
            suffix++;
        }

        var result = new List<LineDiffEntry>(a.Length + b.Length);
        for (var i = 0; i < prefix; i++)
        {
            result.Add(new LineDiffEntry(LineDiffKind.Same, i + 1, i + 1, a[i]));
        }

        AlignMiddle(a, b, prefix, a.Length - suffix, prefix, b.Length - suffix, result);

        for (var k = suffix; k > 0; k--)
        {
            int i = a.Length - k, j = b.Length - k;
            result.Add(new LineDiffEntry(LineDiffKind.Same, i + 1, j + 1, a[i]));
        }

        return result;
    }

    private static string[] SplitLines(string text)
    {
        if (text.Length == 0)
        {
            return [];
        }

        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        return lines[^1].Length == 0 ? lines[..^1] : lines; // a trailing newline doesn't add an empty line
    }

    private static void AlignMiddle(string[] a, string[] b, int aStart, int aEnd, int bStart, int bEnd, List<LineDiffEntry> result)
    {
        int n = aEnd - aStart, m = bEnd - bStart;
        if ((long)n * m > MaxAlignedCells)
        {
            for (var i = aStart; i < aEnd; i++)
            {
                result.Add(new LineDiffEntry(LineDiffKind.Removed, i + 1, null, a[i]));
            }

            for (var j = bStart; j < bEnd; j++)
            {
                result.Add(new LineDiffEntry(LineDiffKind.Added, null, j + 1, b[j]));
            }

            return;
        }

        // lcs[i, j] = length of the longest common subsequence of a[aStart+i..] and b[bStart+j..]
        var lcs = new int[n + 1, m + 1];
        for (var i = n - 1; i >= 0; i--)
        {
            for (var j = m - 1; j >= 0; j--)
            {
                lcs[i, j] = a[aStart + i] == b[bStart + j]
                    ? lcs[i + 1, j + 1] + 1
                    : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
            }
        }

        int x = 0, y = 0;
        while (x < n || y < m)
        {
            if (x < n && y < m && a[aStart + x] == b[bStart + y])
            {
                result.Add(new LineDiffEntry(LineDiffKind.Same, aStart + x + 1, bStart + y + 1, a[aStart + x]));
                x++;
                y++;
            }
            else if (y < m && (x == n || lcs[x, y + 1] > lcs[x + 1, y]))
            {
                result.Add(new LineDiffEntry(LineDiffKind.Added, null, bStart + y + 1, b[bStart + y]));
                y++;
            }
            else
            {
                result.Add(new LineDiffEntry(LineDiffKind.Removed, aStart + x + 1, null, a[aStart + x]));
                x++;
            }
        }
    }
}
