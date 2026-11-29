using System.Text.RegularExpressions;
using MerDiff.Core.Text;

namespace MerDiff.Core.Sequence;

/// <summary>The state of one <see cref="SequenceParser.Parse"/> call. Use each instance once.</summary>
internal sealed partial class SequenceParserState
{
    private static readonly Dictionary<string, string> SectionKeywords = new(StringComparer.Ordinal)
    {
        ["else"] = "alt",
        ["and"] = "par",
        ["option"] = "critical",
    };

    private static readonly HashSet<string> BlockKeywords = new(StringComparer.Ordinal)
    {
        "loop", "alt", "opt", "par", "critical", "break", "rect",
    };

    private static readonly HashSet<string> UnsupportedKeywords = new(StringComparer.Ordinal)
    {
        "create", "destroy", "link", "links", "properties", "details", "par_over",
    };

    private readonly string _text;
    private readonly SequenceDiagram _d = new();
    private readonly Stack<SequenceItem> _blocks = new();
    private string? _box;
    private int _boxLine;
    private bool _headerSeen;

    /// <summary>Mermaid's statement counter; see <see cref="SequenceItem.RenderIndex"/>.</summary>
    private int _renderIndex;

    /// <summary>Prepares to parse <paramref name="text"/>.</summary>
    /// <param name="text">The full diagram text.</param>
    public SequenceParserState(string text) => _text = text;

    [GeneratedRegex(@"^(?<kind>participant|actor)\s+(?<id>.+?)(?:\s+as\s+(?<alias>.+))?$")]
    private static partial Regex Participant();

    // Longest arrows first, so '-->>' isn't read as '-->' followed by '>'.
    [GeneratedRegex(@"^(?<from>[^:]+?)\s*(?<arrow><<-->>|<<->>|-->>|->>|-->|->|--x|-x|--\)|-\))\s*(?<marker>[+-])?\s*(?<to>[^:]+?)\s*(?::\s*(?<text>.*))?$")]
    private static partial Regex Message();

    [GeneratedRegex(@"^[Nn]ote\s+(?<placement>left of|right of|over)\s+(?<who>[^:]+?)\s*:\s*(?<text>.*)$")]
    private static partial Regex Note();

    [GeneratedRegex(@"^(?<kw>accTitle|accDescr)\s*:\s*(?<text>.*)$")]
    private static partial Regex Accessibility();

    [GeneratedRegex(@"^title(?:\s*:\s*|\s+)(?<text>.*)$")]
    private static partial Regex Title();

    /// <summary>Parses the text.</summary>
    /// <returns>The parsed diagram.</returns>
    /// <exception cref="MermaidSyntaxException">The text uses unsupported or invalid syntax.</exception>
    public SequenceDiagram Run()
    {
        var lines = _text.Replace("\r\n", "\n").Split('\n');
        for (var i = SkipFrontMatter(lines); i < lines.Length; i++)
        {
            var trimmed = lines[i].Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith("%%", StringComparison.Ordinal))
            {
                continue;
            }

            var start = 0;
            foreach (var stmt in lines[i].Split(';'))
            {
                var t = stmt.Trim();
                var column = start + (stmt.Length - stmt.TrimStart().Length) + 1;
                start += stmt.Length + 1;
                if (t.Length == 0)
                {
                    continue;
                }

                if (!_headerSeen)
                {
                    if (t != "sequenceDiagram")
                    {
                        throw new MermaidSyntaxException($"expected a 'sequenceDiagram' header but found '{t}'", i + 1, column);
                    }

                    _headerSeen = true;
                    continue;
                }

                ParseStatement(t, i + 1, column);
            }
        }

        if (!_headerSeen)
        {
            throw new MermaidSyntaxException("expected a 'sequenceDiagram' header", 1, 1);
        }

        if (_blocks.Count > 0)
        {
            var open = _blocks.Peek();
            throw new MermaidSyntaxException($"'{open.BlockKind}' block is never closed with 'end'", open.Line, 1);
        }

        if (_box is not null)
        {
            throw new MermaidSyntaxException("'box' is never closed with 'end'", _boxLine, 1);
        }

        return _d;
    }

    private static int SkipFrontMatter(string[] lines)
    {
        if (lines.Length == 0 || lines[0].Trim() != "---")
        {
            return 0;
        }

        var close = Array.FindIndex(lines, 1, l => l.Trim() == "---");
        return close < 0
            ? throw new MermaidSyntaxException("front matter starting with '---' is never closed", 1, 1)
            : close + 1;
    }

    private List<SequenceItem> CurrentItems => _blocks.Count == 0 ? _d.Items : _blocks.Peek().Sections[^1].Items;

    private void ParseStatement(string t, int line, int column)
    {
        var space = t.IndexOfAny([' ', '\t']);
        var keyword = space < 0 ? t : t[..space];
        var rest = space < 0 ? "" : t[(space + 1)..].Trim();

        if (UnsupportedKeywords.Contains(keyword))
        {
            throw new MermaidSyntaxException($"'{keyword}' isn't supported yet", line, column);
        }

        switch (keyword)
        {
            case "participant" or "actor":
                DeclareParticipant(t, line, column);
                return;
            case "box":
                if (_box is not null || _blocks.Count > 0)
                {
                    throw new MermaidSyntaxException("'box' can't be nested", line, column);
                }

                _box = TextNormalizer.CollapseWhitespace(rest);
                _boxLine = line;
                return;
            case "end" when rest.Length == 0:
                CloseBlockOrBox(line, column);
                return;
            case "autonumber":
                _d.Autonumber = TextNormalizer.CollapseWhitespace(rest);
                _renderIndex++;
                return;
            case "activate" or "deactivate":
                if (rest.Length == 0)
                {
                    throw new MermaidSyntaxException($"'{keyword}' needs a participant", line, column);
                }

                Ensure(rest, line);
                Add(new SequenceItem
                {
                    Kind = keyword == "activate" ? SequenceItemKind.Activate : SequenceItemKind.Deactivate,
                    Participants = [rest],
                    Line = line,
                });
                return;
        }

        if (BlockKeywords.Contains(keyword))
        {
            var block = new SequenceItem { Kind = SequenceItemKind.Block, BlockKind = keyword, Text = TextNormalizer.CollapseWhitespace(rest), Line = line };
            block.Sections.Add(new SequenceSection { Label = block.Text });
            CurrentItems.Add(block);
            _blocks.Push(block);
            _renderIndex++;
            return;
        }

        if (SectionKeywords.TryGetValue(keyword, out var owner))
        {
            if (_blocks.Count == 0 || _blocks.Peek().BlockKind != owner)
            {
                throw new MermaidSyntaxException($"'{keyword}' is only allowed inside '{owner}'", line, column);
            }

            _blocks.Peek().Sections.Add(new SequenceSection { Label = TextNormalizer.CollapseWhitespace(rest) });
            _renderIndex++;
            return;
        }

        if (keyword.Equals("note", StringComparison.OrdinalIgnoreCase))
        {
            ParseNote(t, line, column);
            return;
        }

        if (Accessibility().Match(t) is { Success: true } acc)
        {
            var value = TextNormalizer.CollapseWhitespace(acc.Groups["text"].Value);
            if (acc.Groups["kw"].Value == "accTitle")
            {
                _d.AccTitle = value;
            }
            else
            {
                _d.AccDescr = value;
            }

            return;
        }

        if (keyword.StartsWith("accDescr", StringComparison.Ordinal))
        {
            throw new MermaidSyntaxException("only single-line 'accDescr: …' is supported", line, column);
        }

        if (keyword.StartsWith("title", StringComparison.Ordinal) && Title().Match(t) is { Success: true } title)
        {
            _d.Title = TextNormalizer.CollapseWhitespace(title.Groups["text"].Value);
            return;
        }

        ParseMessage(t, line, column);
    }

    private void DeclareParticipant(string t, int line, int column)
    {
        var m = Participant().Match(t);
        if (!m.Success)
        {
            throw new MermaidSyntaxException("expected 'participant <id>' or 'participant <id> as <label>'", line, column);
        }

        var id = m.Groups["id"].Value.Trim();
        if (id.Contains("@{", StringComparison.Ordinal))
        {
            throw new MermaidSyntaxException("participant metadata ('@{ … }') isn't supported yet", line, column);
        }

        var participant = Ensure(id, line);
        participant.Kind = m.Groups["kind"].Value == "actor" ? ParticipantKind.Actor : ParticipantKind.Participant;
        participant.Label = m.Groups["alias"].Success ? TextNormalizer.Label(m.Groups["alias"].Value) : id;
        participant.Box = _box;
    }

    private void CloseBlockOrBox(int line, int column)
    {
        if (_blocks.Count > 0)
        {
            _renderIndex++;
            _blocks.Pop().RenderIndex = _renderIndex - 1;
            return;
        }

        if (_box is not null)
        {
            _box = null;
            return;
        }

        throw new MermaidSyntaxException("'end' without a matching block or 'box'", line, column);
    }

    private void ParseNote(string t, int line, int column)
    {
        var m = Note().Match(t);
        if (!m.Success)
        {
            throw new MermaidSyntaxException("expected 'Note left of|right of|over <participant>: <text>'", line, column);
        }

        var who = m.Groups["who"].Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var p in who)
        {
            Ensure(p, line);
        }

        Add(new SequenceItem
        {
            Kind = SequenceItemKind.Note,
            Placement = m.Groups["placement"].Value,
            Participants = who,
            Text = TextNormalizer.CollapseWhitespace(m.Groups["text"].Value),
            Line = line,
        });
    }

    private void ParseMessage(string t, int line, int column)
    {
        var m = Message().Match(t);
        if (!m.Success)
        {
            throw new MermaidSyntaxException($"unsupported sequence diagram statement '{t}'", line, column);
        }

        var from = m.Groups["from"].Value.Trim();
        var to = m.Groups["to"].Value.Trim();
        Ensure(from, line);
        Ensure(to, line);

        var marker = m.Groups["marker"].Value;
        Add(new SequenceItem
        {
            Kind = SequenceItemKind.Message,
            From = from,
            To = to,
            Arrow = m.Groups["arrow"].Value,
            ActivationMarker = marker,
            Text = TextNormalizer.CollapseWhitespace(m.Groups["text"].Value),
            Line = line,
        });

        // Mermaid records the '+'/'-' shorthand as a separate activation statement.
        if (marker.Length > 0)
        {
            _renderIndex++;
        }
    }

    private void Add(SequenceItem item)
    {
        item.RenderIndex = _renderIndex++;
        CurrentItems.Add(item);
    }

    private SequenceParticipant Ensure(string id, int line)
    {
        if (!_d.Participants.TryGetValue(id, out var participant))
        {
            participant = new SequenceParticipant(id) { Line = line };
            _d.Participants[id] = participant;
        }

        return participant;
    }
}
