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

    /// <summary>A sequence diagram participant or actor.</summary>
    Participant,

    /// <summary>A sequence diagram message.</summary>
    Message,

    /// <summary>A sequence diagram note.</summary>
    Note,

    /// <summary>A sequence diagram <c>activate</c> or <c>deactivate</c> statement.</summary>
    Activation,

    /// <summary>A sequence diagram block: <c>loop</c>, <c>alt</c>, <c>opt</c>, <c>par</c>, <c>critical</c>, <c>break</c> or <c>rect</c>.</summary>
    Block,
}
