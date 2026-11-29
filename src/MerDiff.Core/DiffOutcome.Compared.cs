using MerDiff.Core.Diffing;

namespace MerDiff.Core;

public abstract partial record DiffOutcome
{
    /// <summary>Both versions were parsed and compared.</summary>
    /// <param name="Diff">The semantic diff.</param>
    /// <param name="OldMermaid">The old version's Mermaid text with highlight styling added, ready to render.</param>
    /// <param name="NewMermaid">The new version's Mermaid text with highlight styling added, ready to render.</param>
    /// <param name="Overlay">One diagram showing both versions, with removed elements as ghosts.</param>
    public sealed record Compared(DiagramDiff Diff, string OldMermaid, string NewMermaid, OverlayDiagram Overlay) : DiffOutcome;
}
