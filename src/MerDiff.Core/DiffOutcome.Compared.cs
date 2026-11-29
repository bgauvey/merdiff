using MerDiff.Core.Diffing;

namespace MerDiff.Core;

public abstract partial record DiffOutcome
{
    /// <summary>Both versions were parsed and compared.</summary>
    /// <param name="Diff">The semantic diff.</param>
    public sealed record Compared(DiagramDiff Diff) : DiffOutcome;
}
