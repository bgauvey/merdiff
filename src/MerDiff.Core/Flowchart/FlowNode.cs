namespace MerDiff.Core.Flowchart;

/// <summary>A node in a parsed flowchart.</summary>
public sealed class FlowNode
{
    /// <summary>Creates a node with the given ID, labelled with its ID and shaped as a rectangle.</summary>
    /// <param name="id">The node ID as written in the Mermaid source.</param>
    public FlowNode(string id)
    {
        Id = id;
        Label = id;
    }

    /// <summary>The node ID as written in the Mermaid source.</summary>
    public string Id { get; }

    /// <summary>Normalized label. Defaults to the ID when the node has no shape text.</summary>
    public string Label { get; internal set; }

    /// <summary>The node shape. Defaults to <see cref="NodeShape.Rectangle"/>.</summary>
    public NodeShape Shape { get; internal set; } = NodeShape.Rectangle;

    /// <summary>True when the node was declared with a shape, e.g. <c>A[Text]</c>.</summary>
    public bool HasExplicitShape { get; internal set; }

    /// <summary>The subgraph the node belongs to, or null for the top level.</summary>
    public string? SubgraphId { get; internal set; }

    /// <summary>CSS class names from <c>class</c> statements and <c>:::</c> shorthand.</summary>
    public SortedSet<string> Classes { get; } = new(StringComparer.Ordinal);

    /// <summary>Normalized CSS from <c>style</c> statements.</summary>
    public string Style { get; internal set; } = "";

    /// <summary>Normalized <c>click</c> target text.</summary>
    public string Click { get; internal set; } = "";

    /// <summary>1-based line of the first mention.</summary>
    public int Line { get; internal set; }
}
