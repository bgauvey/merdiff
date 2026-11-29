using MerDiff.Core.Text;

namespace MerDiff.Core.Tests;

/// <summary>Tests for the plain line diff used by the fallback view.</summary>
public class LineDiffTests
{
    private static string Render(IEnumerable<LineDiffEntry> entries) =>
        string.Join("|", entries.Select(e => e.Kind switch
        {
            LineDiffKind.Same => $" {e.Text}",
            LineDiffKind.Removed => $"-{e.Text}",
            _ => $"+{e.Text}",
        }));

    [Fact]
    public void Identical_texts_are_all_same()
    {
        var result = LineDiff.Compute("a\nb\n", "a\r\nb");
        Assert.Equal(" a| b", Render(result));
        Assert.All(result, e => Assert.Equal(e.OldLine, e.NewLine));
    }

    [Fact]
    public void Finds_insertions_deletions_and_changes()
    {
        var result = LineDiff.Compute("a\nb\nc\nd", "a\nc\nx\nd\ne");
        Assert.Equal(" a|-b| c|+x| d|+e", Render(result));
    }

    [Fact]
    public void Line_numbers_refer_to_each_side()
    {
        var result = LineDiff.Compute("a\nb\nc", "z\na\nc");
        Assert.Equal(
            [(null, 1), (1, 2), (2, null), (3, 3)],
            result.Select(e => (e.OldLine, e.NewLine)));
    }

    [Fact]
    public void Empty_texts()
    {
        Assert.Empty(LineDiff.Compute("", ""));
        Assert.Equal("+a|+b", Render(LineDiff.Compute("", "a\nb")));
        Assert.Equal("-a", Render(LineDiff.Compute("a", "")));
    }

    [Fact]
    public void Very_large_middle_sections_fall_back_to_removed_then_added()
    {
        var oldText = string.Join("\n", Enumerable.Range(0, 2500).Select(i => $"old {i}"));
        var newText = string.Join("\n", Enumerable.Range(0, 2500).Select(i => $"new {i}"));
        var result = LineDiff.Compute("head\n" + oldText + "\ntail", "head\n" + newText + "\ntail");

        Assert.Equal(5002, result.Count);
        Assert.Equal(LineDiffKind.Same, result[0].Kind);
        Assert.All(result.Skip(1).Take(2500), e => Assert.Equal(LineDiffKind.Removed, e.Kind));
        Assert.All(result.Skip(2501).Take(2500), e => Assert.Equal(LineDiffKind.Added, e.Kind));
        Assert.Equal(LineDiffKind.Same, result[^1].Kind);
    }
}
