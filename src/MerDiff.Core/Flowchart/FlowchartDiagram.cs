namespace MerDiff.Core.Flowchart;

/// <summary>A parsed flowchart: its nodes, edges, subgraphs and diagram-level settings.</summary>
public sealed class FlowchartDiagram
{
    /// <summary>Normalized direction: TB, BT, LR or RL (TD is stored as TB).</summary>
    public string Direction { get; internal set; } = "TB";

    /// <summary>Nodes keyed by ID. Subgraph IDs used as edge endpoints are not included.</summary>
    public Dictionary<string, FlowNode> Nodes { get; } = new(StringComparer.Ordinal);

    /// <summary>Edges in declaration order, so the list index equals <see cref="FlowEdge.Index"/>.</summary>
    public List<FlowEdge> Edges { get; } = [];

    /// <summary>Subgraphs keyed by ID.</summary>
    public Dictionary<string, FlowSubgraph> Subgraphs { get; } = new(StringComparer.Ordinal);

    /// <summary>Normalized CSS for each <c>classDef</c>, keyed by class name.</summary>
    public SortedDictionary<string, string> ClassDefs { get; } = new(StringComparer.Ordinal);

    /// <summary>Normalized CSS from <c>linkStyle default</c>.</summary>
    public string DefaultLinkStyle { get; internal set; } = "";

    /// <summary>The <c>accTitle</c> text, or empty.</summary>
    public string AccTitle { get; internal set; } = "";

    /// <summary>The single-line <c>accDescr</c> text, or empty.</summary>
    public string AccDescr { get; internal set; } = "";
}
