namespace MerDiff.Core.Flowchart;

/// <summary>A subgraph being parsed, with the node IDs mentioned directly inside it.</summary>
internal sealed class OpenSubgraph
{
    /// <summary>Starts tracking a subgraph.</summary>
    /// <param name="subgraph">The subgraph that was just declared.</param>
    public OpenSubgraph(FlowSubgraph subgraph) => Subgraph = subgraph;

    /// <summary>The subgraph being parsed.</summary>
    public FlowSubgraph Subgraph { get; }

    /// <summary>Node IDs mentioned directly inside the subgraph, in order.</summary>
    public List<string> Mentions { get; } = [];
}
