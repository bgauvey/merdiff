namespace MerDiff.Core.Sequence;

/// <summary>How a sequence diagram participant is drawn.</summary>
public enum ParticipantKind
{
    /// <summary>A box: <c>participant</c>, or a participant first used in a message.</summary>
    Participant,

    /// <summary>A stick figure: <c>actor</c>.</summary>
    Actor,
}
