namespace MerDiff.Sources.Tests;

/// <summary>Tests for the default pairing of blocks between two documents.</summary>
public class BlockPairingTests
{
    private static DiagramDocument Markdown(int blocks) =>
        DiagramDocumentLoader.Parse("doc.md", string.Concat(Enumerable.Repeat("```mermaid\nflowchart\n```\n", blocks)));

    [Theory]
    [InlineData(3, 3, 0, 0)]
    [InlineData(1, 4, 0, 0)]
    [InlineData(0, 2, null, 0)]
    [InlineData(2, 0, 0, null)]
    [InlineData(0, 0, null, null)]
    public void Initial_selection_is_the_first_block_on_each_side(int oldBlocks, int newBlocks, int? oldIndex, int? newIndex)
    {
        Assert.Equal((oldIndex, newIndex), BlockPairing.InitialSelection(Markdown(oldBlocks), Markdown(newBlocks)));
    }

    [Theory]
    [InlineData(2, 3, 2)] // same position exists
    [InlineData(2, 1, 0)] // other side has only one block: use it
    [InlineData(2, 2, null)] // no block at that position and several to choose from: let the user choose
    [InlineData(0, 0, null)]
    public void Partner_is_the_block_at_the_same_position(int index, int otherBlocks, int? expected)
    {
        Assert.Equal(expected, BlockPairing.PartnerOf(index, Markdown(otherBlocks)));
    }
}
