using System.Text.RegularExpressions;
using MerDiff.Core.Text;
using static MerDiff.Core.Flowchart.FlowchartSyntax;

namespace MerDiff.Core.Flowchart;

/// <summary>The state of one <see cref="FlowchartParser.Parse"/> call. Use each instance once.</summary>
internal sealed class FlowchartParserState
{
    private readonly string _text;
    private readonly FlowchartDiagram _d = new();
    private readonly Stack<OpenSubgraph> _open = new();
    private readonly List<OpenSubgraph> _closed = [];
    private readonly List<PendingStatement> _styles = [];
    private readonly List<PendingStatement> _classes = [];
    private readonly List<PendingStatement> _clicks = [];
    private readonly List<PendingStatement> _linkStyles = [];
    private bool _headerSeen;

    /// <summary>Prepares to parse <paramref name="text"/>.</summary>
    /// <param name="text">The full diagram text.</param>
    public FlowchartParserState(string text) => _text = text;

    /// <summary>Parses the text.</summary>
    /// <returns>The parsed diagram.</returns>
    /// <exception cref="MermaidSyntaxException">The text uses unsupported or invalid syntax.</exception>
    public FlowchartDiagram Run()
    {
        var lines = _text.Replace("\r\n", "\n").Split('\n');
        for (var i = SkipFrontMatter(lines); i < lines.Length; i++)
        {
            var raw = lines[i];
            var trimmed = raw.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var (stmt, start) in SplitStatements(raw))
            {
                var t = stmt.Trim();
                if (t.Length == 0)
                {
                    continue;
                }

                var column = start + (stmt.Length - stmt.TrimStart().Length) + 1;
                if (!_headerSeen)
                {
                    ParseHeader(t, i + 1, column);
                }
                else
                {
                    ParseStatement(t, i + 1, column);
                }
            }
        }

        if (!_headerSeen)
        {
            throw new MermaidSyntaxException("expected a 'flowchart' or 'graph' header", 1, 1);
        }

        if (_open.Count > 0)
        {
            var sg = _open.Peek().Subgraph;
            throw new MermaidSyntaxException($"subgraph '{sg.Id}' is never closed with 'end'", sg.Line, 1);
        }

        Finish();
        return _d;
    }

    private static int SkipFrontMatter(string[] lines)
    {
        if (lines.Length == 0 || lines[0].Trim() != "---")
        {
            return 0;
        }

        for (var i = 1; i < lines.Length; i++)
        {
            if (lines[i].Trim() == "---")
            {
                return i + 1;
            }
        }

        throw new MermaidSyntaxException("front matter starting with '---' is never closed", 1, 1);
    }

    /// <summary>Splits a line on <c>;</c>, ignoring semicolons inside quotes, shapes and <c>|labels|</c>.</summary>
    private static IEnumerable<(string Statement, int Start)> SplitStatements(string line)
    {
        var depth = 0;
        var inQuote = false;
        var inPipe = false;
        var start = 0;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                inQuote = !inQuote;
            }
            else if (inQuote)
            {
                continue;
            }
            else if (c == '|')
            {
                inPipe = !inPipe;
            }
            else if (inPipe)
            {
                continue;
            }
            else if (c is '[' or '(' or '{')
            {
                depth++;
            }
            else if (c is ']' or ')' or '}')
            {
                depth = Math.Max(0, depth - 1);
            }
            else if (c == ';' && depth == 0)
            {
                yield return (line[start..i], start);
                start = i + 1;
            }
        }

        yield return (line[start..], start);
    }

    private void ParseHeader(string t, int line, int column)
    {
        var m = Header().Match(t);
        if (!m.Success)
        {
            throw new MermaidSyntaxException(
                $"expected a 'flowchart' or 'graph' header but found '{t}'", line, column);
        }

        if (m.Groups["dir"].Success)
        {
            _d.Direction = NormalizeDirection(m.Groups["dir"].Value);
        }

        _headerSeen = true;
    }

    private void ParseStatement(string t, int line, int column)
    {
        var space = t.IndexOfAny([' ', '\t']);
        var keyword = space < 0 ? t : t[..space];
        var rest = space < 0 ? "" : t[(space + 1)..].Trim();

        switch (keyword)
        {
            case "subgraph":
                OpenSubgraphStatement(rest, line, column);
                return;
            case "end" when rest.Length == 0:
                if (_open.Count == 0)
                {
                    throw new MermaidSyntaxException("'end' without a matching 'subgraph'", line, column);
                }

                var closing = _open.Pop();
                closing.Subgraph.EndLine = line;
                _closed.Add(closing);
                return;
            case "direction":
                if (rest is not ("TB" or "TD" or "BT" or "LR" or "RL"))
                {
                    throw new MermaidSyntaxException($"unknown direction '{rest}'", line, column);
                }

                if (_open.Count > 0)
                {
                    _open.Peek().Subgraph.Direction = NormalizeDirection(rest);
                }
                else
                {
                    _d.Direction = NormalizeDirection(rest);
                }

                return;
            case "classDef":
            {
                var (names, style) = RequireTwoParts(rest, "classDef <names> <styles>", line, column);
                foreach (var name in names.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    _d.ClassDefs[name] = TextNormalizer.MergeStyle(_d.ClassDefs.GetValueOrDefault(name, ""), style);
                }

                return;
            }
            case "class":
            {
                var (ids, className) = RequireTwoParts(rest, "class <ids> <className>", line, column);
                _classes.Add(new PendingStatement(line, column, ids, className.Trim()));
                return;
            }
            case "style":
            {
                var (id, style) = RequireTwoParts(rest, "style <id> <styles>", line, column);
                _styles.Add(new PendingStatement(line, column, id, style));
                return;
            }
            case "linkStyle":
            {
                var (indexes, style) = RequireTwoParts(rest, "linkStyle <indexes|default> <styles>", line, column);
                _linkStyles.Add(new PendingStatement(line, column, indexes, style));
                return;
            }
            case "click":
            {
                var (id, action) = RequireTwoParts(rest, "click <id> <action>", line, column);
                _clicks.Add(new PendingStatement(line, column, id, TextNormalizer.CollapseWhitespace(action)));
                return;
            }
        }

        if (t.StartsWith("accTitle", StringComparison.Ordinal) || t.StartsWith("accDescr", StringComparison.Ordinal))
        {
            ParseAccessibility(t, line, column);
            return;
        }

        ParseChain(new StatementScanner(t, line, column));
    }

    private void ParseAccessibility(string t, int line, int column)
    {
        var m = Accessibility().Match(t);
        if (!m.Success)
        {
            throw new MermaidSyntaxException("only single-line 'accTitle: …' and 'accDescr: …' are supported", line, column);
        }

        var value = TextNormalizer.CollapseWhitespace(m.Groups["text"].Value);
        if (m.Groups["kw"].Value == "accTitle")
        {
            _d.AccTitle = value;
        }
        else
        {
            _d.AccDescr = value;
        }
    }

    private static (string First, string Remainder) RequireTwoParts(string rest, string usage, int line, int column)
    {
        var m = TwoParts().Match(rest);
        if (!m.Success)
        {
            throw new MermaidSyntaxException($"expected '{usage}'", line, column);
        }

        return (m.Groups["a"].Value, m.Groups["b"].Value);
    }

    private void OpenSubgraphStatement(string rest, int line, int column)
    {
        if (rest.Length == 0)
        {
            throw new MermaidSyntaxException("'subgraph' needs an ID or title", line, column);
        }

        string id, title;
        var m = SubgraphIdAndTitle().Match(rest);
        if (m.Success)
        {
            id = m.Groups["id"].Value;
            title = TextNormalizer.Label(m.Groups["title"].Value);
        }
        else
        {
            title = TextNormalizer.Label(rest);
            id = title;
        }

        if (_d.Subgraphs.ContainsKey(id))
        {
            throw new MermaidSyntaxException($"subgraph '{id}' is declared more than once", line, column);
        }

        var sg = new FlowSubgraph
        {
            Id = id,
            Title = title,
            ParentId = _open.Count > 0 ? _open.Peek().Subgraph.Id : null,
            Line = line,
        };
        _d.Subgraphs[id] = sg;
        _open.Push(new OpenSubgraph(sg));
    }

    private void ParseChain(StatementScanner sc)
    {
        var groups = new List<List<string>> { ParseGroup(sc) };
        var links = new List<LinkSpec>();
        while (true)
        {
            sc.SkipWhitespace();
            if (sc.AtEnd)
            {
                break;
            }

            var link = ParseLink(sc);
            sc.SkipWhitespace();
            if (sc.AtEnd)
            {
                throw sc.Error("expected a node after the link");
            }

            links.Add(link);
            groups.Add(ParseGroup(sc));
        }

        for (var i = 0; i < links.Count; i++)
        {
            foreach (var source in groups[i])
            {
                foreach (var target in groups[i + 1])
                {
                    _d.Edges.Add(new FlowEdge
                    {
                        Source = source,
                        Target = target,
                        Label = links[i].Label,
                        Line = links[i].Line,
                        StartHead = links[i].Start,
                        EndHead = links[i].End,
                        Index = _d.Edges.Count,
                        SourceLine = sc.Line,
                    });
                }
            }
        }
    }

    private List<string> ParseGroup(StatementScanner sc)
    {
        var ids = new List<string> { ParseNode(sc) };
        while (true)
        {
            var save = sc.Pos;
            sc.SkipWhitespace();
            if (sc.Peek != '&')
            {
                sc.Pos = save;
                return ids;
            }

            sc.Pos++;
            sc.SkipWhitespace();
            ids.Add(ParseNode(sc));
        }
    }

    private string ParseNode(StatementScanner sc)
    {
        var m = sc.Match(NodeId());
        if (!m.Success)
        {
            throw sc.Error($"expected a node ID but found '{sc.Upcoming}'");
        }

        var id = m.Value;
        if (ReservedIds.Contains(id))
        {
            throw sc.Error($"'{id}' is a keyword and can't be used as a node ID");
        }

        if (sc.Peek == '@')
        {
            throw sc.Error("'@' node and edge metadata (for example '@{ shape: … }' or edge IDs) isn't supported yet");
        }

        var save = sc.Pos;
        sc.SkipWhitespace();
        var shape = TryParseShape(sc);
        if (shape is null)
        {
            sc.Pos = save;
        }

        string? cls = null;
        if (sc.StartsWith(":::"))
        {
            sc.Pos += 3;
            var c = sc.Match(ClassName());
            if (!c.Success)
            {
                throw sc.Error("expected a class name after ':::'");
            }

            cls = c.Value;
        }

        if (!_d.Nodes.TryGetValue(id, out var node))
        {
            node = new FlowNode(id) { Line = sc.Line };
            _d.Nodes[id] = node;
        }

        if (shape is { } s)
        {
            node.Shape = s.Shape;
            node.Label = s.Label;
            node.HasExplicitShape = true;
        }

        if (cls is not null)
        {
            node.Classes.Add(cls);
        }

        if (_open.Count > 0)
        {
            _open.Peek().Mentions.Add(id);
        }

        return id;
    }

    private static (NodeShape Shape, string Label)? TryParseShape(StatementScanner sc)
    {
        foreach (var (open, closes) in Shapes)
        {
            if (!sc.StartsWith(open))
            {
                continue;
            }

            sc.Pos += open.Length;
            var textStart = sc.Pos;
            sc.SkipWhitespace();
            if (sc.Peek == '"')
            {
                var endQuote = sc.Text.IndexOf('"', sc.Pos + 1);
                if (endQuote < 0)
                {
                    throw sc.Error("unclosed '\"' in node label");
                }

                var label = sc.Text[(sc.Pos + 1)..endQuote];
                sc.Pos = endQuote + 1;
                sc.SkipWhitespace();
                foreach (var (close, shape) in closes)
                {
                    if (sc.StartsWith(close))
                    {
                        sc.Pos += close.Length;
                        return (shape, TextNormalizer.Label(label));
                    }
                }

                throw sc.Error($"expected '{closes[0].Close}' to close the node shape");
            }

            var best = -1;
            var bestClose = closes[0];
            foreach (var c in closes)
            {
                var idx = sc.Text.IndexOf(c.Close, textStart, StringComparison.Ordinal);
                if (idx >= 0 && (best < 0 || idx < best))
                {
                    best = idx;
                    bestClose = c;
                }
            }

            if (best < 0)
            {
                sc.Pos = textStart - open.Length;
                throw sc.Error($"node shape '{open}' is never closed with '{closes[0].Close}'");
            }

            var text = sc.Text[textStart..best];
            sc.Pos = best + bestClose.Close.Length;
            return (bestClose.Shape, TextNormalizer.Label(text));
        }

        return null;
    }

    private static LinkSpec ParseLink(StatementScanner sc)
    {
        var start = sc.Pos;
        var m = sc.Match(SolidTextLink());
        if (m.Success)
        {
            return TextLink(sc, m, start, LineStyle.Solid, HeadChar(m.Groups["close"].Value[^1]));
        }

        m = sc.Match(DottedTextLink());
        if (m.Success)
        {
            return TextLink(sc, m, start, LineStyle.Dotted, m.Groups["r"].Success ? m.Groups["r"].Value[0] : null);
        }

        m = sc.Match(ThickTextLink());
        if (m.Success)
        {
            return TextLink(sc, m, start, LineStyle.Thick, HeadChar(m.Groups["close"].Value[^1]));
        }

        m = sc.Match(PlainLink());
        if (!m.Success)
        {
            throw sc.Error($"expected a link (such as '-->') but found '{sc.Upcoming}'");
        }

        var hasLeft = m.Groups["l"].Success;
        var hasRight = m.Groups["r"].Success;
        LineStyle line;
        if (m.Groups["inv"].Success)
        {
            if (hasLeft || hasRight)
            {
                sc.Pos = start;
                throw sc.Error("invisible links ('~~~') can't have arrow heads");
            }

            line = LineStyle.Invisible;
        }
        else if (m.Groups["dot"].Success)
        {
            line = LineStyle.Dotted;
        }
        else
        {
            var body = m.Groups["solid"].Success ? m.Groups["solid"].Value : m.Groups["thick"].Value;
            line = m.Groups["solid"].Success ? LineStyle.Solid : LineStyle.Thick;
            if (!hasRight && body.Length < 3)
            {
                // Mermaid reads a two-character body with no closing head (e.g. '<--') as the
                // start of an inline label ('<-- text -->'), so on its own it never renders.
                sc.Pos = start;
                throw sc.Error(hasLeft
                    ? $"'{m.Value}' has a head only on the left, which Mermaid can't render; " +
                      "use a head at both ends (such as '<-->') or swap the nodes and use '-->'"
                    : $"incomplete link '{m.Value}'");
            }
        }

        // Like Mermaid, the end head comes from the trailing character, and a leading head
        // character only draws a start head when it pairs with it ('<…>', 'o…o', 'x…x').
        // Otherwise it's ignored: 'A <--- B' has no heads and 'A o--> B' has only an end arrow.
        char? left = hasLeft ? m.Groups["l"].Value[0] : null;
        char? right = hasRight ? m.Groups["r"].Value[0] : null;
        var startHead = PairedStartHead(left, right);
        var endHead = right is { } r ? Head(r) : ArrowHead.None;

        var label = "";
        var save = sc.Pos;
        sc.SkipWhitespace();
        if (sc.Peek == '|')
        {
            var close = sc.Text.IndexOf('|', sc.Pos + 1);
            if (close < 0)
            {
                throw sc.Error("link label '|' is never closed");
            }

            label = TextNormalizer.Label(sc.Text[(sc.Pos + 1)..close]);
            sc.Pos = close + 1;
        }
        else
        {
            sc.Pos = save;
        }

        return new LinkSpec(line, startHead, endHead, label);
    }

    /// <summary>
    /// Builds an inline-label link (<c>-- text --&gt;</c>). Mermaid is stricter here than for plain
    /// links: a head before the label must pair with the closing head, or the link is invalid.
    /// </summary>
    private static LinkSpec TextLink(StatementScanner sc, Match m, int start, LineStyle line, char? right)
    {
        char? left = m.Groups["l"].Success ? m.Groups["l"].Value[0] : null;
        var startHead = PairedStartHead(left, right);
        if (left is not null && startHead == ArrowHead.None)
        {
            sc.Pos = start;
            throw sc.Error(
                $"the head '{left}' before the link label doesn't pair with the closing head, which Mermaid rejects; " +
                "use matching heads such as '<-- text -->', 'o-- text --o' or 'x-- text --x'");
        }

        var endHead = right is { } r ? Head(r) : ArrowHead.None;
        return new LinkSpec(line, startHead, endHead, TextNormalizer.Label(m.Groups["text"].Value));
    }

    /// <summary>Returns the head character, or null for a closing line character (<c>-</c> or <c>=</c>).</summary>
    private static char? HeadChar(char c) => c is '>' or 'o' or 'x' ? c : null;

    private void Finish()
    {
        // Mermaid gives a node to the first subgraph to close that mentions it, so inner
        // subgraphs win over outer ones and earlier siblings win over later ones.
        foreach (var closed in _closed)
        {
            foreach (var id in closed.Mentions)
            {
                if (_d.Nodes.TryGetValue(id, out var n) && n.SubgraphId is null)
                {
                    n.SubgraphId = closed.Subgraph.Id;
                }
            }
        }

        // Edges may point at a subgraph; those IDs are subgraphs, not nodes.
        foreach (var sgId in _d.Subgraphs.Keys)
        {
            if (_d.Nodes.Remove(sgId, out var n) && n.HasExplicitShape)
            {
                throw new MermaidSyntaxException($"'{sgId}' is used as both a node and a subgraph", n.Line, 1);
            }
        }

        ApplyStyles();
        ApplyClasses();
        ApplyClicks();
        ApplyLinkStyles();
    }

    private void ApplyStyles()
    {
        foreach (var p in _styles)
        {
            if (_d.Subgraphs.TryGetValue(p.Target, out var sg))
            {
                sg.Style = TextNormalizer.MergeStyle(sg.Style, p.Value);
                continue;
            }

            // Like Mermaid, 'style X …' declares X if it doesn't exist yet.
            if (!_d.Nodes.TryGetValue(p.Target, out var n))
            {
                n = new FlowNode(p.Target) { Line = p.Line };
                _d.Nodes[p.Target] = n;
            }

            n.Style = TextNormalizer.MergeStyle(n.Style, p.Value);
        }
    }

    private void ApplyClasses()
    {
        foreach (var p in _classes)
        {
            var classNames = p.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var id in p.Target.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var set = _d.Subgraphs.TryGetValue(id, out var sg) ? sg.Classes
                    : _d.Nodes.TryGetValue(id, out var n) ? n.Classes
                    : null;
                set?.UnionWith(classNames);
            }
        }
    }

    private void ApplyClicks()
    {
        foreach (var p in _clicks)
        {
            if (_d.Nodes.TryGetValue(p.Target, out var n))
            {
                n.Click = p.Value;
            }
        }
    }

    private void ApplyLinkStyles()
    {
        foreach (var p in _linkStyles)
        {
            var style = p.Value.Trim();
            var interp = Interpolate().Match(style);
            if (interp.Success)
            {
                style = $"interpolate:{interp.Groups["curve"].Value}" +
                        (interp.Groups["rest"].Length > 0 ? "," + interp.Groups["rest"].Value : "");
            }

            if (p.Target == "default")
            {
                _d.DefaultLinkStyle = TextNormalizer.MergeStyle(_d.DefaultLinkStyle, style);
                continue;
            }

            foreach (var part in p.Target.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!int.TryParse(part, out var index) || index < 0)
                {
                    throw new MermaidSyntaxException($"linkStyle index '{part}' isn't a number", p.Line, p.Column);
                }

                if (index >= _d.Edges.Count)
                {
                    throw new MermaidSyntaxException(
                        $"linkStyle index {index} is out of range; the diagram has {_d.Edges.Count} links", p.Line, p.Column);
                }

                _d.Edges[index].Style = TextNormalizer.MergeStyle(_d.Edges[index].Style, style);
            }
        }
    }
}
