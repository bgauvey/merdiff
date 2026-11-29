namespace MerDiff.Core.Diffing;

/// <summary>The semantic diff of two versions of one diagram.</summary>
/// <param name="Type">The diagram type both versions share.</param>
/// <param name="Elements">Every element from both versions, including unchanged ones.</param>
/// <param name="DiagramChanges">Diagram-level changes, such as direction or <c>classDef</c> definitions.</param>
public sealed record DiagramDiff(
    DiagramType Type,
    IReadOnlyList<ElementDiff> Elements,
    IReadOnlyList<PropertyChange> DiagramChanges)
{
    /// <summary>Elements whose change is anything other than <see cref="ChangeKind.Unchanged"/>.</summary>
    public IEnumerable<ElementDiff> Changes => Elements.Where(e => e.Change != ChangeKind.Unchanged);

    /// <summary>True when any element or diagram-level property differs.</summary>
    public bool HasDifferences => DiagramChanges.Count > 0 || Changes.Any();
}
