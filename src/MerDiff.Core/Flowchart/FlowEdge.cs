namespace MerDiff.Core.Flowchart;

/// <summary>An edge (link) in a parsed flowchart.</summary>
public sealed class FlowEdge
{
    /// <summary>ID of the node or subgraph the edge starts from.</summary>
    public required string Source { get; init; }

    /// <summary>ID of the node or subgraph the edge points to.</summary>
    public required string Target { get; init; }

    /// <summary>Normalized label, or empty when the edge has none.</summary>
    public string Label { get; init; } = "";

    /// <summary>The line style.</summary>
    public LineStyle Line { get; init; }

    /// <summary>The marker at the source end.</summary>
    public ArrowHead StartHead { get; init; }

    /// <summary>The marker at the target end.</summary>
    public ArrowHead EndHead { get; init; }

    /// <summary>Normalized CSS from <c>linkStyle</c> statements.</summary>
    public string Style { get; internal set; } = "";

    /// <summary>0-based declaration order, as used by <c>linkStyle</c>.</summary>
    public int Index { get; init; }

    /// <summary>1-based source line.</summary>
    public int SourceLine { get; init; }
}
