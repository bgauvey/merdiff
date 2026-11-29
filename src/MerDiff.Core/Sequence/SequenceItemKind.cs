namespace MerDiff.Core.Sequence;

/// <summary>The kind of a <see cref="SequenceItem"/>.</summary>
public enum SequenceItemKind
{
    /// <summary>A message such as <c>A-&gt;&gt;B: text</c>.</summary>
    Message,

    /// <summary>A note such as <c>Note over A,B: text</c>.</summary>
    Note,

    /// <summary>An <c>activate</c> statement.</summary>
    Activate,

    /// <summary>A <c>deactivate</c> statement.</summary>
    Deactivate,

    /// <summary>A block (<c>loop</c>, <c>alt</c>, …) containing one or more sections.</summary>
    Block,
}
