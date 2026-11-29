using MerDiff.Core.Sequence;

namespace MerDiff.Core.Tests;

/// <summary>Tests for the sequence diagram parser.</summary>
public class SequenceParserTests
{
    private static SequenceDiagram Parse(string body) => SequenceParser.Parse("sequenceDiagram\n" + body);

    private static IEnumerable<SequenceItem> Flatten(IEnumerable<SequenceItem> items) =>
        items.SelectMany(i => new[] { i }.Concat(Flatten(i.Sections.SelectMany(s => s.Items))));

    [Fact]
    public void Render_indexes_match_the_data_ids_mermaid_12_draws()
    {
        // The data-id values below were read from Mermaid 12.4.0's SVG for this exact diagram.
        var d = Parse("""
                actor U as User
                participant W as Web app
                participant API
                U->>W: m0 open
                Note right of U: n0 note
                loop L0 outer
                    W->>+API: m1 request
                    alt A0 ok
                        API-->>-W: m2 data
                        Note over W,API: n1 note
                    else A0 else
                        API--xW: m3 error
                    end
                    loop L1 inner
                        W->>W: m4 self
                    end
                end
                activate W
                W-)U: m5 async
                deactivate W
                opt O0 opt
                    U->>W: m6
                end
            """);

        var byText = Flatten(d.Items).Where(i => i.Kind != SequenceItemKind.Activate && i.Kind != SequenceItemKind.Deactivate)
            .ToDictionary(i => i.Text, i => i.RenderIndex);
        Assert.Equal(0, byText["m0 open"]);
        Assert.Equal(1, byText["n0 note"]);
        Assert.Equal(3, byText["m1 request"]);
        Assert.Equal(6, byText["m2 data"]);
        Assert.Equal(8, byText["n1 note"]);
        Assert.Equal(10, byText["m3 error"]);
        Assert.Equal(11, byText["A0 ok"]);
        Assert.Equal(13, byText["m4 self"]);
        Assert.Equal(14, byText["L1 inner"]);
        Assert.Equal(15, byText["L0 outer"]);
        Assert.Equal(17, byText["m5 async"]);
        Assert.Equal(20, byText["m6"]);
        Assert.Equal(21, byText["O0 opt"]);
    }

    [Fact]
    public void Participants_have_aliases_kinds_and_boxes()
    {
        var d = Parse("""
            box Aqua Frontend
                actor U as User
                participant W as "Web app"
            end
            participant API
            U->>DB: implicit
            """);

        Assert.Equal(ParticipantKind.Actor, d.Participants["U"].Kind);
        Assert.Equal("User", d.Participants["U"].Label);
        Assert.Equal("Web app", d.Participants["W"].Label);
        Assert.Equal("Aqua Frontend", d.Participants["W"].Box);
        Assert.Null(d.Participants["API"].Box);
        Assert.Equal("DB", d.Participants["DB"].Label);
    }

    [Theory]
    [InlineData("A->B: t", "->")]
    [InlineData("A-->B: t", "-->")]
    [InlineData("A->>B: t", "->>")]
    [InlineData("A-->>B: t", "-->>")]
    [InlineData("A<<->>B: t", "<<->>")]
    [InlineData("A<<-->>B: t", "<<-->>")]
    [InlineData("A-xB: t", "-x")]
    [InlineData("A--xB: t", "--x")]
    [InlineData("A-)B: t", "-)")]
    [InlineData("A--)B: t", "--)")]
    public void Parses_every_arrow(string statement, string arrow)
    {
        var message = Assert.Single(Parse(statement).Items);
        Assert.Equal((SequenceItemKind.Message, "A", "B", arrow, "t"), (message.Kind, message.From, message.To, message.Arrow, message.Text));
    }

    [Fact]
    public void Parses_activation_shorthand_and_participant_names_with_spaces()
    {
        var d = Parse("Web app->>+Order service: place   order\nOrder service-->>-Web app: ok");
        Assert.Equal(("Web app", "Order service", "+", "place order"), (d.Items[0].From, d.Items[0].To, d.Items[0].ActivationMarker, d.Items[0].Text));
        Assert.Equal("-", d.Items[1].ActivationMarker);
    }

    [Fact]
    public void Parses_notes_and_activations()
    {
        var d = Parse("Note over A,B: shared\nnote left of A: left\nactivate A\ndeactivate A");
        Assert.Equal(("over", "shared"), (d.Items[0].Placement, d.Items[0].Text));
        Assert.Equal(["A", "B"], d.Items[0].Participants);
        Assert.Equal("left of", d.Items[1].Placement);
        Assert.Equal([SequenceItemKind.Activate, SequenceItemKind.Deactivate], d.Items.Skip(2).Select(i => i.Kind));
    }

    [Fact]
    public void Parses_blocks_with_sections()
    {
        var d = Parse("""
            par Alice to Bob
                A->>B: hi
            and Alice to John
                A->>J: hi
            end
            critical Connect
                A->>DB: connect
            option Timeout
                A->>A: retry
            end
            """);

        Assert.Equal(["Alice to Bob", "Alice to John"], d.Items[0].Sections.Select(s => s.Label));
        Assert.Equal("J", d.Items[0].Sections[1].Items[0].To);
        Assert.Equal(("critical", 2), (d.Items[1].BlockKind, d.Items[1].Sections.Count));
    }

    [Fact]
    public void Reads_diagram_level_settings_and_ignores_comments_and_front_matter()
    {
        var d = SequenceParser.Parse("---\ntitle: x\n---\nsequenceDiagram\n%% comment\nautonumber 10 5\ntitle Checkout\naccTitle: Flow\nA->>B: hi; B->>A: ok");
        Assert.Equal("10 5", d.Autonumber);
        Assert.Equal("Checkout", d.Title);
        Assert.Equal("Flow", d.AccTitle);
        Assert.Equal(2, d.Items.Count);
    }

    [Theory]
    [InlineData("A->>B: hi", "flowchart LR", 1, "header")]
    [InlineData("create participant C", "sequenceDiagram", 2, "'create' isn't supported")]
    [InlineData("destroy A", "sequenceDiagram", 2, "'destroy' isn't supported")]
    [InlineData("participant A@{ \"type\": \"database\" }", "sequenceDiagram", 2, "metadata")]
    [InlineData("loop forever\nA->>B: hi", "sequenceDiagram", 2, "never closed")]
    [InlineData("else nope", "sequenceDiagram", 2, "only allowed inside 'alt'")]
    [InlineData("end", "sequenceDiagram", 2, "without a matching")]
    [InlineData("this is not a statement", "sequenceDiagram", 2, "unsupported sequence diagram statement")]
    [InlineData("link A: Docs @ https://example.com", "sequenceDiagram", 2, "'link' isn't supported")]
    public void Unsupported_or_invalid_syntax_reports_line(string body, string header, int line, string fragment)
    {
        var ex = Assert.Throws<MermaidSyntaxException>(() => SequenceParser.Parse(header + "\n" + body));
        Assert.Equal(line, ex.Line);
        Assert.Contains(fragment, ex.Message);
    }
}
