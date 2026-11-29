using MerDiff.Core.Diffing;

namespace MerDiff.Sources;

/// <summary>One Mermaid diagram found in a file.</summary>
/// <param name="Index">0-based position of the block within its file.</param>
/// <param name="Text">The diagram text, with <c>\n</c> line endings and fence indentation removed.</param>
/// <param name="StartLine">1-based line in the file where the diagram text starts (after the opening fence).</param>
/// <param name="Heading">The nearest Markdown heading before the block, or null if there is none.</param>
/// <param name="HeaderLine">The diagram's header line, such as <c>flowchart LR</c>, or null for an empty block.</param>
/// <param name="Type">The diagram type, detected from the header line.</param>
public sealed record MermaidBlock(
    int Index,
    string Text,
    int StartLine,
    string? Heading,
    string? HeaderLine,
    DiagramType Type)
{
    /// <summary>The longest header line shown in <see cref="Label"/> before it is shortened.</summary>
    public const int MaxHeaderLength = 60;

    /// <summary>
    /// A label for block pickers: the nearest heading plus the header line, for example
    /// <c>Architecture — flowchart LR</c>. The UI adds the block number.
    /// </summary>
    public string Label
    {
        get
        {
            var header = HeaderLine is null ? "(empty diagram)"
                : HeaderLine.Length <= MaxHeaderLength ? HeaderLine
                : HeaderLine[..(MaxHeaderLength - 1)] + "…";
            return Heading is null ? header : $"{Heading} — {header}";
        }
    }
}
