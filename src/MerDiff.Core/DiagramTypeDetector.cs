using MerDiff.Core.Diffing;

namespace MerDiff.Core;

/// <summary>Works out which kind of Mermaid diagram a piece of text is.</summary>
public static class DiagramTypeDetector
{
    /// <summary>
    /// Finds the diagram type from the first keyword, skipping front matter, blank lines and
    /// <c>%%</c> comments.
    /// </summary>
    /// <param name="text">The Mermaid text.</param>
    /// <returns>
    /// The detected type, and the keyword itself (for messages about unsupported types).
    /// The keyword is empty when the type is <see cref="DiagramType.Unknown"/>.
    /// </returns>
    public static (DiagramType Type, string Keyword) Detect(string text)
    {
        var header = FindHeaderLine(text);
        if (header is null)
        {
            return (DiagramType.Unknown, "");
        }

        var keyword = header.Split([' ', '\t', ';'], 2)[0];
        var type = keyword switch
        {
            "flowchart" or "graph" or "flowchart-elk" => DiagramType.Flowchart,
            "sequenceDiagram" => DiagramType.Sequence,
            "classDiagram" or "classDiagram-v2" => DiagramType.Class,
            "stateDiagram" or "stateDiagram-v2" => DiagramType.State,
            "erDiagram" => DiagramType.EntityRelationship,
            _ => DiagramType.Other,
        };
        return (type, keyword);
    }

    /// <summary>
    /// Finds the diagram's header line (for example <c>flowchart LR</c>): the first line that isn't
    /// blank, a <c>%%</c> comment or directive, or part of YAML front matter.
    /// </summary>
    /// <param name="text">The Mermaid text.</param>
    /// <returns>The trimmed header line, or null when there is none or the front matter is never closed.</returns>
    public static string? FindHeaderLine(string text)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n');
        var i = 0;
        if (lines.Length > 0 && lines[0].Trim() == "---")
        {
            i = Array.FindIndex(lines, 1, l => l.Trim() == "---") + 1;
            if (i == 0)
            {
                return null;
            }
        }

        for (; i < lines.Length; i++)
        {
            var t = lines[i].Trim();
            if (t.Length > 0 && !t.StartsWith("%%", StringComparison.Ordinal))
            {
                return t;
            }
        }

        return null;
    }
}
