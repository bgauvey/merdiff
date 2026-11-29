using MerDiff.Core.Flowchart;

namespace MerDiff.Core.Tests;

public class FlowchartParserTests
{
    private static FlowchartDiagram Parse(string body, string header = "flowchart LR") =>
        FlowchartParser.Parse(header + "\n" + body);

    [Theory]
    [InlineData("flowchart", "TB")]
    [InlineData("flowchart TD", "TB")]
    [InlineData("graph LR", "LR")]
    [InlineData("flowchart BT", "BT")]
    [InlineData("flowchart-elk RL", "RL")]
    public void Header_sets_normalized_direction(string header, string expected)
    {
        Assert.Equal(expected, FlowchartParser.Parse(header + "\nA").Direction);
    }

    [Fact]
    public void Header_and_statements_can_share_a_line()
    {
        var d = FlowchartParser.Parse("graph TD;A-->B;B-->C");
        Assert.Equal(2, d.Edges.Count);
    }

    [Theory]
    [InlineData("A[text]", NodeShape.Rectangle)]
    [InlineData("A(text)", NodeShape.Rounded)]
    [InlineData("A([text])", NodeShape.Stadium)]
    [InlineData("A[[text]]", NodeShape.Subroutine)]
    [InlineData("A[(text)]", NodeShape.Cylinder)]
    [InlineData("A((text))", NodeShape.Circle)]
    [InlineData("A(((text)))", NodeShape.DoubleCircle)]
    [InlineData("A>text]", NodeShape.Asymmetric)]
    [InlineData("A{text}", NodeShape.Rhombus)]
    [InlineData("A{{text}}", NodeShape.Hexagon)]
    [InlineData("A[/text/]", NodeShape.Parallelogram)]
    [InlineData(@"A[\text\]", NodeShape.ParallelogramAlt)]
    [InlineData(@"A[/text\]", NodeShape.Trapezoid)]
    [InlineData(@"A[\text/]", NodeShape.TrapezoidAlt)]
    public void Parses_node_shapes(string statement, NodeShape shape)
    {
        var node = Parse(statement).Nodes["A"];
        Assert.Equal(shape, node.Shape);
        Assert.Equal("text", node.Label);
    }

    [Theory]
    [InlineData("A[\"a ; b [c]\"]", "a ; b [c]")]
    [InlineData("A[\"`**bold** text`\"]", "**bold** text")]
    [InlineData("A[  lots   of\tspace ]", "lots of space")]
    [InlineData("A", "A")]
    public void Normalizes_labels(string statement, string label)
    {
        Assert.Equal(label, Parse(statement).Nodes["A"].Label);
    }

    [Theory]
    [InlineData("A --> B", LineStyle.Solid, ArrowHead.None, ArrowHead.Arrow)]
    [InlineData("A --- B", LineStyle.Solid, ArrowHead.None, ArrowHead.None)]
    [InlineData("A ----> B", LineStyle.Solid, ArrowHead.None, ArrowHead.Arrow)]
    [InlineData("A -.-> B", LineStyle.Dotted, ArrowHead.None, ArrowHead.Arrow)]
    [InlineData("A -.- B", LineStyle.Dotted, ArrowHead.None, ArrowHead.None)]
    [InlineData("A ==> B", LineStyle.Thick, ArrowHead.None, ArrowHead.Arrow)]
    [InlineData("A === B", LineStyle.Thick, ArrowHead.None, ArrowHead.None)]
    [InlineData("A ~~~ B", LineStyle.Invisible, ArrowHead.None, ArrowHead.None)]
    [InlineData("A --o B", LineStyle.Solid, ArrowHead.None, ArrowHead.Circle)]
    [InlineData("A --x B", LineStyle.Solid, ArrowHead.None, ArrowHead.Cross)]
    [InlineData("A <--> B", LineStyle.Solid, ArrowHead.Arrow, ArrowHead.Arrow)]
    [InlineData("A o--o B", LineStyle.Solid, ArrowHead.Circle, ArrowHead.Circle)]
    [InlineData("A x--x B", LineStyle.Solid, ArrowHead.Cross, ArrowHead.Cross)]
    [InlineData("A <==> B", LineStyle.Thick, ArrowHead.Arrow, ArrowHead.Arrow)]
    [InlineData("A <-.-> B", LineStyle.Dotted, ArrowHead.Arrow, ArrowHead.Arrow)]
    [InlineData("A-->B", LineStyle.Solid, ArrowHead.None, ArrowHead.Arrow)]
    // A leading head character that doesn't pair with the trailing one is ignored, as in Mermaid.
    [InlineData("A <--- B", LineStyle.Solid, ArrowHead.None, ArrowHead.None)]
    [InlineData("A o--- B", LineStyle.Solid, ArrowHead.None, ArrowHead.None)]
    [InlineData("A x--- B", LineStyle.Solid, ArrowHead.None, ArrowHead.None)]
    [InlineData("A <=== B", LineStyle.Thick, ArrowHead.None, ArrowHead.None)]
    [InlineData("A <-.- B", LineStyle.Dotted, ArrowHead.None, ArrowHead.None)]
    [InlineData("A o--> B", LineStyle.Solid, ArrowHead.None, ArrowHead.Arrow)]
    [InlineData("A <--x B", LineStyle.Solid, ArrowHead.None, ArrowHead.Cross)]
    [InlineData("A x--o B", LineStyle.Solid, ArrowHead.None, ArrowHead.Circle)]
    public void Parses_link_styles(string statement, LineStyle line, ArrowHead start, ArrowHead end)
    {
        var edge = Assert.Single(Parse(statement).Edges);
        Assert.Equal(("A", "B"), (edge.Source, edge.Target));
        Assert.Equal(line, edge.Line);
        Assert.Equal(start, edge.StartHead);
        Assert.Equal(end, edge.EndHead);
    }

    [Theory]
    [InlineData("A -->|yes| B")]
    [InlineData("A --> |\"yes\"| B")]
    [InlineData("A -- yes --> B")]
    [InlineData("A-- yes -->B")]
    public void Link_label_forms_are_equivalent(string statement)
    {
        var edge = Assert.Single(Parse(statement).Edges);
        Assert.Equal("yes", edge.Label);
        Assert.Equal(ArrowHead.Arrow, edge.EndHead);
    }

    [Theory]
    [InlineData("A -. maybe .-> B", LineStyle.Dotted)]
    [InlineData("A == sure ==> B", LineStyle.Thick)]
    public void Inline_labels_on_dotted_and_thick_links(string statement, LineStyle line)
    {
        var edge = Assert.Single(Parse(statement).Edges);
        Assert.Equal(line, edge.Line);
        Assert.NotEmpty(edge.Label);
    }

    [Theory]
    [InlineData("A <-- both --> B", LineStyle.Solid, ArrowHead.Arrow)]
    [InlineData("A o-- both --o B", LineStyle.Solid, ArrowHead.Circle)]
    [InlineData("A x-- both --x B", LineStyle.Solid, ArrowHead.Cross)]
    [InlineData("A <-. both .-> B", LineStyle.Dotted, ArrowHead.Arrow)]
    [InlineData("A x== both ==x B", LineStyle.Thick, ArrowHead.Cross)]
    public void Inline_labels_with_paired_heads_at_both_ends(string statement, LineStyle line, ArrowHead head)
    {
        var edge = Assert.Single(Parse(statement).Edges);
        Assert.Equal(line, edge.Line);
        Assert.Equal((head, head), (edge.StartHead, edge.EndHead));
        Assert.Equal("both", edge.Label);
    }

    [Theory]
    [InlineData("A <-- B", "head only on the left")]
    [InlineData("A o-- B", "head only on the left")]
    [InlineData("A x-- B", "head only on the left")]
    [InlineData("A <== B", "head only on the left")]
    [InlineData("A o-- text --> B", "doesn't pair")]
    [InlineData("A <-- text --- B", "doesn't pair")]
    [InlineData("A x== text ==> B", "doesn't pair")]
    public void Links_Mermaid_cannot_render_are_rejected(string statement, string fragment)
    {
        var ex = Assert.Throws<MermaidSyntaxException>(() => Parse(statement));
        Assert.Contains(fragment, ex.Reason);
        Assert.Equal(3, ex.Column); // points at the start of the link
    }

    [Fact]
    public void Chains_and_groups_expand_to_edges()
    {
        var d = Parse("A & B --> C & D --> E");
        Assert.Equal(
            ["A->C", "A->D", "B->C", "B->D", "C->E", "D->E"],
            d.Edges.Select(e => $"{e.Source}->{e.Target}"));
        Assert.Equal(Enumerable.Range(0, 6), d.Edges.Select(e => e.Index));
    }

    [Fact]
    public void Ids_may_contain_hyphens_but_links_still_split()
    {
        var edge = Assert.Single(Parse("my-node-->other_node").Edges);
        Assert.Equal(("my-node", "other_node"), (edge.Source, edge.Target));
    }

    [Fact]
    public void Later_shape_declaration_wins()
    {
        var node = Parse("A --> B\nA{Decide}").Nodes["A"];
        Assert.Equal(NodeShape.Rhombus, node.Shape);
        Assert.Equal("Decide", node.Label);
    }

    [Fact]
    public void Inner_subgraph_owns_its_nodes()
    {
        var d = Parse("""
            subgraph outer
                subgraph inner [Inner title]
                    A
                end
                B --> A
            end
            C
            """);
        Assert.Equal("inner", d.Nodes["A"].SubgraphId);
        Assert.Equal("outer", d.Nodes["B"].SubgraphId);
        Assert.Null(d.Nodes["C"].SubgraphId);
        Assert.Equal("outer", d.Subgraphs["inner"].ParentId);
        Assert.Equal("Inner title", d.Subgraphs["inner"].Title);
    }

    [Fact]
    public void Subgraph_title_without_id_uses_title_as_id()
    {
        var d = Parse("subgraph My services\nA\nend");
        Assert.Equal("My services", d.Nodes["A"].SubgraphId);
    }

    [Fact]
    public void Subgraph_can_be_an_edge_endpoint_without_becoming_a_node()
    {
        var d = Parse("subgraph one\nA\nend\nX --> one");
        Assert.False(d.Nodes.ContainsKey("one"));
        Assert.Equal("one", Assert.Single(d.Edges).Target);
    }

    [Fact]
    public void Subgraph_direction_is_recorded()
    {
        Assert.Equal("BT", Parse("subgraph s\ndirection BT\nA\nend").Subgraphs["s"].Direction);
    }

    [Fact]
    public void Styling_statements_apply_to_nodes_edges_and_subgraphs()
    {
        var d = Parse("""
            classDef hot fill:#f96 , STROKE:#333
            A:::hot --> B
            class B,S cold
            style A stroke-width:2px
            style S fill:#eee
            linkStyle 0 interpolate basis stroke:red
            linkStyle default stroke:#999
            click A "https://example.com" "Docs"
            subgraph S
                C
            end
            """);
        Assert.Equal("fill:#f96,stroke:#333", d.ClassDefs["hot"]);
        Assert.Equal(["hot"], d.Nodes["A"].Classes);
        Assert.Equal(["cold"], d.Nodes["B"].Classes);
        Assert.Equal(["cold"], d.Subgraphs["S"].Classes);
        Assert.Equal("stroke-width:2px", d.Nodes["A"].Style);
        Assert.Equal("fill:#eee", d.Subgraphs["S"].Style);
        Assert.Equal("interpolate:basis,stroke:red", d.Edges[0].Style);
        Assert.Equal("stroke:#999", d.DefaultLinkStyle);
        Assert.Equal("\"https://example.com\" \"Docs\"", d.Nodes["A"].Click);
    }

    [Fact]
    public void Front_matter_comments_and_directives_are_ignored()
    {
        var d = FlowchartParser.Parse("""
            ---
            title: Example
            config:
              theme: dark
            ---
            %%{init: {"flowchart": {"curve": "linear"}}}%%
            flowchart LR
                %% a comment
                A --> B
            """);
        Assert.Single(d.Edges);
    }

    [Fact]
    public void Accessibility_lines_are_recorded()
    {
        var d = Parse("accTitle: Order flow\naccDescr: How an order moves\nA");
        Assert.Equal("Order flow", d.AccTitle);
        Assert.Equal("How an order moves", d.AccDescr);
    }

    [Theory]
    [InlineData("A --> B", "sequenceDiagram", 1, "header")]
    [InlineData("A@{ shape: rect }", "flowchart LR", 2, "'@'")]
    [InlineData("e1@--> B", "flowchart LR", 2, "'@'")]
    [InlineData("A[unclosed --> B", "flowchart LR", 2, "never closed")]
    [InlineData("A -- B", "flowchart LR", 2, "incomplete link")]
    [InlineData("A -->", "flowchart LR", 2, "expected a node after the link")]
    [InlineData("end", "flowchart LR", 2, "without a matching 'subgraph'")]
    [InlineData("subgraph S\nA", "flowchart LR", 2, "never closed with 'end'")]
    [InlineData("A --> B\nlinkStyle 3 stroke:red", "flowchart LR", 3, "out of range")]
    [InlineData("accDescr {\nlong\n}", "flowchart LR", 2, "single-line")]
    public void Unsupported_or_invalid_syntax_reports_line(string body, string header, int line, string fragment)
    {
        var ex = Assert.Throws<MermaidSyntaxException>(() => FlowchartParser.Parse(header + "\n" + body));
        Assert.Equal(line, ex.Line);
        Assert.Contains(fragment, ex.Message);
        Assert.StartsWith($"Unsupported syntax at line {line}", ex.Message);
    }

    [Fact]
    public void Error_column_points_at_the_problem()
    {
        var ex = Assert.Throws<MermaidSyntaxException>(() => FlowchartParser.Parse("flowchart LR\n    A --> B@{ shape: rect }"));
        Assert.Equal(2, ex.Line);
        Assert.Equal(12, ex.Column);
    }
}
