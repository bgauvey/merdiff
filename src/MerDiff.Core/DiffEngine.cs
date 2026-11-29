using MerDiff.Core.Diffing;
using MerDiff.Core.Flowchart;

namespace MerDiff.Core;

/// <summary>Entry point: detects the diagram type and runs the matching parser and differ.</summary>
public static class DiffEngine
{
    /// <summary>Compares two versions of a Mermaid diagram.</summary>
    /// <param name="oldText">The old version's Mermaid text.</param>
    /// <param name="newText">The new version's Mermaid text.</param>
    /// <returns>
    /// A <see cref="DiffOutcome.Compared"/> with the semantic diff, both sides' highlighted Mermaid
    /// text and the overlay, or a <see cref="DiffOutcome.Fallback"/>
    /// when the types differ, the type isn't supported yet, or either side fails to parse.
    /// Never throws for bad diagram text.
    /// </returns>
    public static DiffOutcome Compare(string oldText, string newText)
    {
        var (oldType, oldKeyword) = DiagramTypeDetector.Detect(oldText);
        var (newType, newKeyword) = DiagramTypeDetector.Detect(newText);

        if (oldType != newType || (oldType == DiagramType.Other && oldKeyword != newKeyword))
        {
            return new DiffOutcome.Fallback(
                FallbackReason.DifferentTypes,
                $"The two versions are different diagram types ('{Describe(oldKeyword)}' and '{Describe(newKeyword)}').",
                oldType, newType);
        }

        if (oldType != DiagramType.Flowchart)
        {
            return new DiffOutcome.Fallback(
                FallbackReason.UnsupportedType,
                $"MerDiff can't compare '{Describe(oldKeyword)}' diagrams yet.",
                oldType, newType);
        }

        FlowchartDiagram oldDiagram, newDiagram;
        try
        {
            oldDiagram = FlowchartParser.Parse(oldText);
        }
        catch (MermaidSyntaxException ex)
        {
            return SyntaxFallback(DiffSide.Old, ex, oldType, newType);
        }

        try
        {
            newDiagram = FlowchartParser.Parse(newText);
        }
        catch (MermaidSyntaxException ex)
        {
            return SyntaxFallback(DiffSide.New, ex, oldType, newType);
        }

        var diff = FlowchartDiffer.Compare(oldDiagram, newDiagram);
        return new DiffOutcome.Compared(
            diff,
            FlowchartHighlighter.Highlight(oldText, oldDiagram, diff, DiffSide.Old),
            FlowchartHighlighter.Highlight(newText, newDiagram, diff, DiffSide.New),
            FlowchartOverlayBuilder.Build(newText, oldDiagram, newDiagram, diff));
    }

    private static DiffOutcome.Fallback SyntaxFallback(DiffSide side, MermaidSyntaxException ex, DiagramType oldType, DiagramType newType) =>
        new(
            FallbackReason.SyntaxError,
            $"The {side.ToString().ToLowerInvariant()} version couldn't be compared. {ex.Message}",
            oldType, newType, side, ex);

    private static string Describe(string keyword) => keyword.Length == 0 ? "empty" : keyword;
}
