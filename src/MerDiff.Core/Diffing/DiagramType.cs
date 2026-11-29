namespace MerDiff.Core.Diffing;

/// <summary>The kind of Mermaid diagram, detected from its first keyword.</summary>
public enum DiagramType
{
    /// <summary>No diagram keyword was found, for example in empty text.</summary>
    Unknown,

    /// <summary>A <c>flowchart</c> or <c>graph</c> diagram.</summary>
    Flowchart,

    /// <summary>A <c>sequenceDiagram</c>.</summary>
    Sequence,

    /// <summary>A <c>classDiagram</c>.</summary>
    Class,

    /// <summary>A <c>stateDiagram</c>.</summary>
    State,

    /// <summary>An <c>erDiagram</c> (entity relationship).</summary>
    EntityRelationship,

    /// <summary>Any other Mermaid diagram type, such as <c>pie</c> or <c>gantt</c>.</summary>
    Other,
}
