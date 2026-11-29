namespace MerDiff.Core.Diffing;

/// <summary>The comparison result for one node, edge or subgraph.</summary>
/// <param name="Kind">Whether this is a node, edge or subgraph.</param>
/// <param name="OldId">ID in the old version, or null if the element was added.</param>
/// <param name="NewId">ID in the new version, or null if the element was removed.</param>
/// <param name="Change">How the element changed.</param>
/// <param name="Properties">The properties that differ. Empty for added, removed and unchanged elements.</param>
/// <param name="OldIndex">Edges only: declaration index in the old version (the index <c>linkStyle</c> uses).</param>
/// <param name="NewIndex">Edges only: declaration index in the new version.</param>
public sealed record ElementDiff(
    ElementKind Kind,
    string? OldId,
    string? NewId,
    ChangeKind Change,
    IReadOnlyList<PropertyChange> Properties,
    int? OldIndex = null,
    int? NewIndex = null)
{
    /// <summary>The new ID, or the old one for removed elements.</summary>
    /// <exception cref="InvalidOperationException">Neither <see cref="OldId"/> nor <see cref="NewId"/> is set.</exception>
    public string Id => NewId ?? OldId ?? throw new InvalidOperationException("Element has no ID.");
}
