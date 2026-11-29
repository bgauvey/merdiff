namespace MerDiff.Sources;

/// <summary>
/// Chooses which Mermaid block on one side is compared with which block on the other.
/// By default block <em>n</em> pairs with block <em>n</em>; the user can change either side.
/// </summary>
public static class BlockPairing
{
    /// <summary>The blocks selected when both files are first loaded.</summary>
    /// <param name="oldDocument">The old (left) document.</param>
    /// <param name="newDocument">The new (right) document.</param>
    /// <returns>
    /// Block 0 on each side, or null for a side with no blocks.
    /// </returns>
    public static (int? OldIndex, int? NewIndex) InitialSelection(DiagramDocument oldDocument, DiagramDocument newDocument)
    {
        int? oldIndex = oldDocument.Blocks.Count > 0 ? 0 : null;
        return (oldIndex, oldIndex is { } i ? PartnerOf(i, newDocument) : FirstOrNull(newDocument));
    }

    /// <summary>The default partner for a block chosen on the other side: the block at the same position.</summary>
    /// <param name="index">The 0-based block index chosen on one side.</param>
    /// <param name="otherDocument">The document on the other side.</param>
    /// <returns>
    /// <paramref name="index"/> when the other document has a block there. When it doesn't, its
    /// only block if it has exactly one, otherwise null so the user chooses.
    /// </returns>
    public static int? PartnerOf(int index, DiagramDocument otherDocument)
    {
        var count = otherDocument.Blocks.Count;
        if (index >= 0 && index < count)
        {
            return index;
        }

        return count == 1 ? 0 : null;
    }

    private static int? FirstOrNull(DiagramDocument document) => document.Blocks.Count > 0 ? 0 : null;
}
