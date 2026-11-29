using System.Text.RegularExpressions;
using MerDiff.Core;

namespace MerDiff.Sources;

/// <summary>
/// Finds the Mermaid diagrams embedded in a Markdown document, following CommonMark's fenced
/// code block rules closely enough that examples inside other code blocks are not picked up.
/// </summary>
/// <remarks>
/// Recognized: <c>```mermaid</c> and <c>~~~mermaid</c> fences (three or more characters, indented up
/// to three spaces, info string matched case-insensitively on its first word), unclosed fences
/// running to the end of the document, and Azure DevOps wiki <c>::: mermaid</c> … <c>:::</c> blocks.
/// Headings for labels come from ATX (<c># Title</c>) and setext (<c>Title</c> over <c>===</c> or
/// <c>---</c>) headings. YAML front matter at the top of the document is skipped.
/// </remarks>
public static partial class MarkdownMermaidExtractor
{
    [GeneratedRegex(@"^(?<indent> {0,3})(?<fence>`{3,}|~{3,})(?<info>.*)$")]
    private static partial Regex OpeningFence();

    [GeneratedRegex(@"^ {0,3}(?<fence>`{3,}|~{3,})[ \t]*$")]
    private static partial Regex ClosingFence();

    [GeneratedRegex(@"^ {0,3}:::[ \t]*mermaid[ \t]*$", RegexOptions.IgnoreCase)]
    private static partial Regex AzureDevOpsOpening();

    [GeneratedRegex(@"^ {0,3}:::[ \t]*$")]
    private static partial Regex AzureDevOpsClosing();

    [GeneratedRegex(@"^ {0,3}#{1,6}(?:[ \t]+(?<text>.*?))?(?:[ \t]+#+)?[ \t]*$")]
    private static partial Regex AtxHeading();

    [GeneratedRegex(@"^ {0,3}(?:=+|-+)[ \t]*$")]
    private static partial Regex SetextUnderline();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    /// <summary>Extracts every Mermaid block from Markdown text.</summary>
    /// <param name="markdown">The Markdown document.</param>
    /// <returns>The blocks in document order, numbered from 0. Empty when there are none.</returns>
    public static IReadOnlyList<MermaidBlock> Extract(string markdown)
    {
        var lines = markdown.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var blocks = new List<MermaidBlock>();
        string? heading = null;
        var paragraph = new List<string>();

        for (var i = SkipFrontMatter(lines); i < lines.Length; i++)
        {
            var line = lines[i];

            var fence = OpeningFence().Match(line);
            if (fence.Success && IsValidOpening(fence))
            {
                var fenceText = fence.Groups["fence"].Value;
                var close = FindClosingFence(lines, i + 1, fenceText[0], fenceText.Length);
                if (FirstWord(fence.Groups["info"].Value).Equals("mermaid", StringComparison.OrdinalIgnoreCase))
                {
                    var indent = fence.Groups["indent"].Length;
                    var body = lines[(i + 1)..close].Select(l => RemoveIndent(l, indent));
                    blocks.Add(CreateBlock(blocks.Count, body, i + 2, heading));
                }

                i = close;
                paragraph.Clear();
                continue;
            }

            if (AzureDevOpsOpening().IsMatch(line))
            {
                var close = Array.FindIndex(lines, i + 1, l => AzureDevOpsClosing().IsMatch(l));
                if (close < 0)
                {
                    close = lines.Length;
                }

                blocks.Add(CreateBlock(blocks.Count, lines[(i + 1)..close], i + 2, heading));
                i = close;
                paragraph.Clear();
                continue;
            }

            var atx = AtxHeading().Match(line);
            if (atx.Success)
            {
                heading = NullIfEmpty(Collapse(atx.Groups["text"].Value));
                paragraph.Clear();
                continue;
            }

            if (paragraph.Count > 0 && SetextUnderline().IsMatch(line))
            {
                heading = NullIfEmpty(Collapse(string.Join(" ", paragraph)));
                paragraph.Clear();
                continue;
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                paragraph.Clear();
            }
            else
            {
                paragraph.Add(line.Trim());
            }
        }

        return blocks;
    }

    private static int SkipFrontMatter(string[] lines)
    {
        if (lines.Length == 0 || lines[0].TrimEnd() != "---")
        {
            return 0;
        }

        var close = Array.FindIndex(lines, 1, l => l.TrimEnd() is "---" or "...");
        return close < 0 ? 0 : close + 1;
    }

    /// <summary>CommonMark: the info string of a backtick fence may not contain a backtick.</summary>
    private static bool IsValidOpening(Match fence) =>
        fence.Groups["fence"].Value[0] != '`' || !fence.Groups["info"].Value.Contains('`');

    /// <summary>Returns the index of the closing fence line, or the line count when the fence is never closed.</summary>
    private static int FindClosingFence(string[] lines, int from, char fenceChar, int minLength)
    {
        for (var j = from; j < lines.Length; j++)
        {
            var m = ClosingFence().Match(lines[j]);
            if (m.Success && m.Groups["fence"].Value[0] == fenceChar && m.Groups["fence"].Length >= minLength)
            {
                return j;
            }
        }

        return lines.Length;
    }

    /// <summary>CommonMark: remove up to the opening fence's indentation from each content line.</summary>
    private static string RemoveIndent(string line, int indent)
    {
        var n = 0;
        while (n < indent && n < line.Length && line[n] == ' ')
        {
            n++;
        }

        return line[n..];
    }

    private static MermaidBlock CreateBlock(int index, IEnumerable<string> body, int startLine, string? heading)
    {
        var text = string.Join("\n", body);
        var (type, _) = DiagramTypeDetector.Detect(text);
        return new MermaidBlock(index, text, startLine, heading, DiagramTypeDetector.FindHeaderLine(text), type);
    }

    private static string FirstWord(string info)
    {
        var trimmed = info.Trim();
        var end = trimmed.IndexOfAny([' ', '\t', '{']);
        return end < 0 ? trimmed : trimmed[..end];
    }

    private static string Collapse(string s) => Whitespace().Replace(s.Trim(), " ");

    private static string? NullIfEmpty(string s) => s.Length == 0 ? null : s;
}
