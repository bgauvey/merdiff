namespace MerDiff.Core.Sequence;

/// <summary>A parsed sequence diagram: its participants and its ordered statements.</summary>
public sealed class SequenceDiagram
{
    /// <summary>Participants keyed by ID. Their declaration order doesn't count as a change.</summary>
    public Dictionary<string, SequenceParticipant> Participants { get; } = new(StringComparer.Ordinal);

    /// <summary>The top-level statements, in order.</summary>
    public List<SequenceItem> Items { get; } = [];

    /// <summary>The <c>autonumber</c> statement's arguments (empty when present without any), or null when absent.</summary>
    public string? Autonumber { get; internal set; }

    /// <summary>The <c>title</c>, or empty.</summary>
    public string Title { get; internal set; } = "";

    /// <summary>The <c>accTitle</c> text, or empty.</summary>
    public string AccTitle { get; internal set; } = "";

    /// <summary>The single-line <c>accDescr</c> text, or empty.</summary>
    public string AccDescr { get; internal set; } = "";
}
