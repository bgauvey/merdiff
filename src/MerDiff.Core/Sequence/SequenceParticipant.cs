namespace MerDiff.Core.Sequence;

/// <summary>A participant or actor in a parsed sequence diagram.</summary>
public sealed class SequenceParticipant
{
    /// <summary>Creates a participant labelled with its ID.</summary>
    /// <param name="id">The participant ID as used in messages.</param>
    public SequenceParticipant(string id)
    {
        Id = id;
        Label = id;
    }

    /// <summary>The participant ID as used in messages.</summary>
    public string Id { get; }

    /// <summary>The displayed name: the <c>as</c> alias, or the ID.</summary>
    public string Label { get; internal set; }

    /// <summary>Whether it is drawn as a box or a stick figure.</summary>
    public ParticipantKind Kind { get; internal set; }

    /// <summary>The title (including any colour) of the <c>box</c> it is declared in, or null.</summary>
    public string? Box { get; internal set; }

    /// <summary>1-based line of the first mention.</summary>
    public int Line { get; internal set; }
}
