using MerDiff.Core.Diffing;

namespace MerDiff.Core;

public abstract partial record DiffOutcome
{
    /// <summary>Both versions were parsed and compared.</summary>
    /// <param name="Diff">The semantic diff.</param>
    /// <param name="OldMermaid">
    /// The old version's Mermaid text, ready to render. Flowcharts carry their highlight styling in
    /// the text; sequence diagrams are unchanged, and their highlights are applied to the rendered SVG
    /// using the render indexes in <paramref name="Diff"/>.
    /// </param>
    /// <param name="NewMermaid">The new version's Mermaid text, ready to render (see <paramref name="OldMermaid"/>).</param>
    /// <param name="Overlay">For flowcharts, one diagram showing both versions with removed elements as ghosts; otherwise null.</param>
    public sealed record Compared(DiagramDiff Diff, string OldMermaid, string NewMermaid, OverlayDiagram? Overlay) : DiffOutcome;
}
