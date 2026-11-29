namespace MerDiff.Core.Sequence;

/// <summary>
/// One statement in a sequence diagram's ordered body: a message, note, activation or block.
/// Which properties apply depends on <see cref="Kind"/>.
/// </summary>
public sealed class SequenceItem
{
    /// <summary>What the statement is.</summary>
    public required SequenceItemKind Kind { get; init; }

    /// <summary>Messages: the sending participant.</summary>
    public string From { get; init; } = "";

    /// <summary>Messages: the receiving participant.</summary>
    public string To { get; init; } = "";

    /// <summary>Messages: the arrow as written, such as <c>-&gt;&gt;</c>, <c>--)</c> or <c>-x</c>.</summary>
    public string Arrow { get; init; } = "";

    /// <summary>Messages: <c>+</c> (activate the receiver), <c>-</c> (deactivate the sender) or empty.</summary>
    public string ActivationMarker { get; init; } = "";

    /// <summary>The normalized message text, note text or block label.</summary>
    public string Text { get; init; } = "";

    /// <summary>Notes: <c>left of</c>, <c>right of</c> or <c>over</c>.</summary>
    public string Placement { get; init; } = "";

    /// <summary>Notes: the participants it is placed against. Activations: the one participant.</summary>
    public IReadOnlyList<string> Participants { get; init; } = [];

    /// <summary>Blocks: <c>loop</c>, <c>alt</c>, <c>opt</c>, <c>par</c>, <c>critical</c>, <c>break</c> or <c>rect</c>.</summary>
    public string BlockKind { get; init; } = "";

    /// <summary>Blocks: the sections, the first holding the block's own body.</summary>
    public List<SequenceSection> Sections { get; } = [];

    /// <summary>
    /// The item's position in Mermaid's internal statement list. Mermaid tags the drawn element with
    /// <c>data-id="i{RenderIndex}"</c>, which is how highlights find it in the SVG. Blocks use the index
    /// of their <c>end</c>; activations aren't drawn as separate elements.
    /// </summary>
    public int RenderIndex { get; internal set; }

    /// <summary>1-based source line.</summary>
    public int Line { get; init; }
}
