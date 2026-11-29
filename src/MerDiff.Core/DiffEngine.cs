using MerDiff.Core.Diffing;
using MerDiff.Core.Flowchart;
using MerDiff.Core.Sequence;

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

        return oldType switch
        {
            DiagramType.Flowchart => Compare(oldText, newText, oldType, FlowchartParser.Parse, (o, n) =>
            {
                var diff = FlowchartDiffer.Compare(o, n);
                return new DiffOutcome.Compared(
                    diff,
                    FlowchartHighlighter.Highlight(oldText, o, diff, DiffSide.Old),
                    FlowchartHighlighter.Highlight(newText, n, diff, DiffSide.New),
                    FlowchartOverlayBuilder.Build(newText, o, n, diff));
            }),
            DiagramType.Sequence => Compare(oldText, newText, oldType, SequenceParser.Parse,
                (o, n) => new DiffOutcome.Compared(SequenceDiffer.Compare(o, n), oldText, newText, null)),
            _ => new DiffOutcome.Fallback(
                FallbackReason.UnsupportedType,
                $"MerDiff can't compare '{Describe(oldKeyword)}' diagrams yet.",
                oldType, newType),
        };
    }

    /// <summary>Parses both sides, turning a parse error into a syntax fallback that names the side.</summary>
    private static DiffOutcome Compare<T>(string oldText, string newText, DiagramType type, Func<string, T> parse, Func<T, T, DiffOutcome> compare)
    {
        T oldDiagram, newDiagram;
        try
        {
            oldDiagram = parse(oldText);
        }
        catch (MermaidSyntaxException ex)
        {
            return SyntaxFallback(DiffSide.Old, ex, type, type);
        }

        try
        {
            newDiagram = parse(newText);
        }
        catch (MermaidSyntaxException ex)
        {
            return SyntaxFallback(DiffSide.New, ex, type, type);
        }

        return compare(oldDiagram, newDiagram);
    }

    private static DiffOutcome.Fallback SyntaxFallback(DiffSide side, MermaidSyntaxException ex, DiagramType oldType, DiagramType newType) =>
        new(
            FallbackReason.SyntaxError,
            $"The {side.ToString().ToLowerInvariant()} version couldn't be compared. {ex.Message}",
            oldType, newType, side, ex);

    private static string Describe(string keyword) => keyword.Length == 0 ? "empty" : keyword;
}
