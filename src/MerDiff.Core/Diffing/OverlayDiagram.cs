namespace MerDiff.Core.Diffing;

/// <summary>
/// A single diagram showing both versions at once: the new version with its changes highlighted,
/// plus the removed elements drawn as faded "ghosts".
/// </summary>
/// <param name="Mermaid">The overlay's Mermaid text, ready to render.</param>
/// <param name="GhostIds">Old ID to ghost ID, for removed nodes and subgraphs.</param>
/// <param name="GhostEdgeIndexes">Old declaration index to overlay declaration index, for removed edges.</param>
public sealed record OverlayDiagram(
    string Mermaid,
    IReadOnlyDictionary<string, string> GhostIds,
    IReadOnlyDictionary<int, int> GhostEdgeIndexes)
{
    /// <summary>Finds where an element is drawn in the overlay.</summary>
    /// <param name="element">A node, edge or subgraph from the diff.</param>
    /// <returns>
    /// The element's ID in the overlay (the ghost ID for removed elements, otherwise the new ID) and,
    /// for edges, its declaration index in the overlay. The ID is null when the element isn't drawn.
    /// </returns>
    public (string? Id, int? EdgeIndex) Locate(ElementDiff element)
    {
        if (element.Change != ChangeKind.Removed)
        {
            return (element.NewId, element.NewIndex);
        }

        if (element.Kind == ElementKind.Edge)
        {
            return element.OldIndex is { } i && GhostEdgeIndexes.TryGetValue(i, out var ghostIndex)
                ? (element.OldId, ghostIndex)
                : (null, null);
        }

        return element.OldId is { } id && GhostIds.TryGetValue(id, out var ghostId) ? (ghostId, null) : (null, null);
    }
}
