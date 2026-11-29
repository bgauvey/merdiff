using MerDiff.Core.Diffing;

namespace MerDiff.Core;

public abstract partial record DiffOutcome
{
    /// <summary>The versions couldn't be compared semantically; show them without highlights.</summary>
    /// <param name="Reason">Why the comparison fell back.</param>
    /// <param name="Message">A message for the UI banner.</param>
    /// <param name="OldType">The detected type of the old version.</param>
    /// <param name="NewType">The detected type of the new version.</param>
    /// <param name="Side">For <see cref="FallbackReason.SyntaxError"/>: the version that failed to parse.</param>
    /// <param name="Error">For <see cref="FallbackReason.SyntaxError"/>: the parse error, with line and column.</param>
    public sealed record Fallback(
        FallbackReason Reason,
        string Message,
        DiagramType OldType,
        DiagramType NewType,
        DiffSide? Side = null,
        MermaidSyntaxException? Error = null) : DiffOutcome;
}
