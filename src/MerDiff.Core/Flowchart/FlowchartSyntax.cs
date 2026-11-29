using System.Text.RegularExpressions;

namespace MerDiff.Core.Flowchart;

/// <summary>Regexes, the shape table and small token helpers shared by the flowchart parser.</summary>
internal static partial class FlowchartSyntax
{
    /// <summary>IDs that are keywords and can't name a node.</summary>
    public static readonly IReadOnlySet<string> ReservedIds = new HashSet<string>(StringComparer.Ordinal) { "end", "subgraph" };

    /// <summary>
    /// Node shape delimiters, longest opener first so <c>((</c> wins over <c>(</c>. Some openers
    /// have several closers (for example <c>[/</c> closes as a parallelogram or a trapezoid).
    /// </summary>
    public static readonly (string Open, (string Close, NodeShape Shape)[] Closes)[] Shapes =
    [
        ("(((", [(")))", NodeShape.DoubleCircle)]),
        ("((", [("))", NodeShape.Circle)]),
        ("([", [("])", NodeShape.Stadium)]),
        ("[[", [("]]", NodeShape.Subroutine)]),
        ("[(", [(")]", NodeShape.Cylinder)]),
        ("[/", [("/]", NodeShape.Parallelogram), ("\\]", NodeShape.Trapezoid)]),
        ("[\\", [("\\]", NodeShape.ParallelogramAlt), ("/]", NodeShape.TrapezoidAlt)]),
        ("[", [("]", NodeShape.Rectangle)]),
        ("(", [(")", NodeShape.Rounded)]),
        ("{{", [("}}", NodeShape.Hexagon)]),
        ("{", [("}", NodeShape.Rhombus)]),
        (">", [("]", NodeShape.Asymmetric)]),
    ];

    /// <summary>The diagram header with an optional direction.</summary>
    [GeneratedRegex(@"^(?:flowchart|graph|flowchart-elk)(?:\s+(?<dir>TB|TD|BT|LR|RL))?$")]
    public static partial Regex Header();

    /// <summary>A node ID. Hyphens are allowed only between word characters, so <c>A--&gt;B</c> still splits.</summary>
    [GeneratedRegex(@"\G[\p{L}\p{N}_](?:[\p{L}\p{N}_]|-(?=[\p{L}\p{N}_]))*")]
    public static partial Regex NodeId();

    /// <summary>A class name after <c>:::</c>.</summary>
    [GeneratedRegex(@"\G[\p{L}\p{N}_-]+")]
    public static partial Regex ClassName();

    /// <summary>A solid link with inline text: <c>-- text --&gt;</c>, optionally with a head before the text.</summary>
    [GeneratedRegex(@"\G(?<l>[<ox])?--\s+(?<text>.+?)\s*(?<close>-{2,}[>ox]|-{3,})")]
    public static partial Regex SolidTextLink();

    /// <summary>A dotted link with inline text: <c>-. text .-&gt;</c>, optionally with a head before the text.</summary>
    [GeneratedRegex(@"\G(?<l>[<ox])?-\.\s+(?<text>.+?)\s*\.+-(?<r>[>ox])?")]
    public static partial Regex DottedTextLink();

    /// <summary>A thick link with inline text: <c>== text ==&gt;</c>, optionally with a head before the text.</summary>
    [GeneratedRegex(@"\G(?<l>[<ox])?==\s+(?<text>.+?)\s*(?<close>={2,}[>ox]|={3,})")]
    public static partial Regex ThickTextLink();

    /// <summary>A link without inline text, with optional heads at either end.</summary>
    [GeneratedRegex(@"\G(?<l>[<ox])?(?:(?<solid>-{2,})|(?<dot>-\.+-)|(?<thick>={2,})|(?<inv>~{3,}))(?<r>[>ox])?")]
    public static partial Regex PlainLink();

    /// <summary>The <c>id[title]</c> form of a subgraph declaration.</summary>
    [GeneratedRegex(@"^(?<id>[^\s\[\]""]+)\s*\[(?<title>.*)\]$")]
    public static partial Regex SubgraphIdAndTitle();

    /// <summary>A first token and the rest of the statement.</summary>
    [GeneratedRegex(@"^(?<a>\S+)\s+(?<b>.+)$")]
    public static partial Regex TwoParts();

    /// <summary>The <c>interpolate &lt;curve&gt;</c> prefix of a <c>linkStyle</c> statement.</summary>
    [GeneratedRegex(@"^interpolate\s+(?<curve>\S+)\s*(?<rest>.*)$")]
    public static partial Regex Interpolate();

    /// <summary>A single-line <c>accTitle:</c> or <c>accDescr:</c> statement.</summary>
    [GeneratedRegex(@"^(?<kw>accTitle|accDescr)\s*:\s*(?<text>.*)$")]
    public static partial Regex Accessibility();

    /// <summary>Normalizes a direction so <c>TD</c> and <c>TB</c> compare equal.</summary>
    /// <param name="direction">A direction keyword.</param>
    /// <returns>The direction, with <c>TD</c> replaced by <c>TB</c>.</returns>
    public static string NormalizeDirection(string direction) => direction == "TD" ? "TB" : direction;

    /// <summary>Maps a head character to an <see cref="ArrowHead"/>.</summary>
    /// <param name="c">One of <c>&gt;</c>, <c>&lt;</c>, <c>o</c> or <c>x</c>.</param>
    /// <returns>The arrow head, or <see cref="ArrowHead.None"/> for any other character.</returns>
    public static ArrowHead Head(char c) => c switch
    {
        '>' or '<' => ArrowHead.Arrow,
        'o' => ArrowHead.Circle,
        'x' => ArrowHead.Cross,
        _ => ArrowHead.None,
    };

    /// <summary>
    /// Mermaid's rule for start heads: a leading head character only draws a start head when it
    /// pairs with the trailing one (<c>&lt;</c> with <c>&gt;</c>, <c>o</c> with <c>o</c>, <c>x</c> with
    /// <c>x</c>). In any other case Mermaid ignores it.
    /// </summary>
    /// <param name="left">The leading head character, or null.</param>
    /// <param name="right">The trailing head character, or null.</param>
    /// <returns>The start head, or <see cref="ArrowHead.None"/> when the characters don't pair.</returns>
    public static ArrowHead PairedStartHead(char? left, char? right) =>
        (left, right) is ('<', '>') or ('o', 'o') or ('x', 'x') ? Head(right!.Value) : ArrowHead.None;

    private static readonly IReadOnlyDictionary<NodeShape, (string Open, string Close)> ShapeDelimiters =
        Shapes.SelectMany(s => s.Closes.Select(c => (c.Shape, s.Open, c.Close)))
            .ToDictionary(x => x.Shape, x => (x.Open, x.Close));

    /// <summary>Writes a node declaration such as <c>A["Label"]</c> or <c>A{"Label"}</c>.</summary>
    /// <param name="id">The node ID.</param>
    /// <param name="shape">The node shape.</param>
    /// <param name="label">The label text; double quotes are escaped as <c>#quot;</c>.</param>
    /// <returns>The declaration.</returns>
    public static string DeclareNode(string id, NodeShape shape, string label)
    {
        var (open, close) = ShapeDelimiters[shape];
        return $"{id}{open}{Quote(label)}{close}";
    }

    /// <summary>Writes an edge statement such as <c>A -.->|"label"| B</c>.</summary>
    /// <param name="source">The source node or subgraph ID.</param>
    /// <param name="target">The target node or subgraph ID.</param>
    /// <param name="edge">The edge whose line style, heads and label to write.</param>
    /// <returns>The statement.</returns>
    public static string EdgeStatement(string source, string target, FlowEdge edge)
    {
        var end = HeadChar(edge.EndHead, atStart: false);
        var link = edge.Line switch
        {
            LineStyle.Invisible => "~~~",
            LineStyle.Dotted => "-.-" + end,
            LineStyle.Thick => end.Length > 0 ? "==" + end : "===",
            _ => end.Length > 0 ? "--" + end : "---",
        };

        // Mermaid only draws a start head when it pairs with the end head (see PairedStartHead).
        if (edge.Line != LineStyle.Invisible && edge.StartHead != ArrowHead.None && edge.StartHead == edge.EndHead)
        {
            link = HeadChar(edge.StartHead, atStart: true) + link;
        }

        var label = edge.Label.Length > 0 && edge.Line != LineStyle.Invisible ? $"|{Quote(edge.Label)}|" : "";
        return $"{source} {link}{label} {target}";
    }

    private static string Quote(string text) => $"\"{text.Replace("\"", "#quot;", StringComparison.Ordinal)}\"";

    private static string HeadChar(ArrowHead head, bool atStart) => head switch
    {
        ArrowHead.Arrow => atStart ? "<" : ">",
        ArrowHead.Circle => "o",
        ArrowHead.Cross => "x",
        _ => "",
    };
}
