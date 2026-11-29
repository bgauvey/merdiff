namespace MerDiff.Core.Diffing;

/// <summary>The kind of diagram element an <see cref="ElementDiff"/> describes.</summary>
public enum ElementKind
{
    /// <summary>A flowchart subgraph.</summary>
    Subgraph,

    /// <summary>A flowchart node.</summary>
    Node,

    /// <summary>A flowchart edge (link).</summary>
    Edge,
}
