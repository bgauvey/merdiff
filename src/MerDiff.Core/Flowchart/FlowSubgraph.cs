namespace MerDiff.Core.Flowchart;

/// <summary>A subgraph in a parsed flowchart.</summary>
public sealed class FlowSubgraph
{
    /// <summary>The subgraph ID. When the source gives only a title, the title is the ID.</summary>
    public required string Id { get; init; }

    /// <summary>The normalized title shown on the diagram.</summary>
    public required string Title { get; init; }

    /// <summary>ID of the enclosing subgraph, or null for a top-level subgraph.</summary>
    public string? ParentId { get; init; }

    /// <summary>Normalized direction from a <c>direction</c> statement inside the subgraph, or null.</summary>
    public string? Direction { get; internal set; }

    /// <summary>CSS class names from <c>class</c> statements.</summary>
    public SortedSet<string> Classes { get; } = new(StringComparer.Ordinal);

    /// <summary>Normalized CSS from <c>style</c> statements.</summary>
    public string Style { get; internal set; } = "";

    /// <summary>1-based line of the <c>subgraph</c> statement.</summary>
    public int Line { get; init; }

    /// <summary>1-based line of the subgraph's closing <c>end</c> statement.</summary>
    public int EndLine { get; internal set; }
}
