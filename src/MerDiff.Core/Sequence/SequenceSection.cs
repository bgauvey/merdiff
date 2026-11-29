namespace MerDiff.Core.Sequence;

/// <summary>
/// One section of a block: the body of a <c>loop</c>, or one branch of an <c>alt</c>/<c>else</c>,
/// <c>par</c>/<c>and</c> or <c>critical</c>/<c>option</c>.
/// </summary>
public sealed class SequenceSection
{
    /// <summary>The section's label: the block's label for the first section, otherwise the <c>else</c>/<c>and</c>/<c>option</c> text.</summary>
    public string Label { get; init; } = "";

    /// <summary>The section's statements, in order.</summary>
    public List<SequenceItem> Items { get; } = [];
}
