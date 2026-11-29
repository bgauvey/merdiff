using MerDiff.Core.Diffing;
using MerDiff.Core.Flowchart;

namespace MerDiff.Core.Tests;

/// <summary>Tests for the overlay diagram (new version plus ghosts of removed elements).</summary>
public class FlowchartOverlayBuilderTests
{
    private static readonly string FixtureRoot = Path.Combine(AppContext.BaseDirectory, "fixtures", "flowchart");

    private static DiffOutcome.Compared Compare(string oldText, string newText) =>
        Assert.IsType<DiffOutcome.Compared>(DiffEngine.Compare(oldText, newText));

    public static TheoryData<string> Fixtures()
    {
        var data = new TheoryData<string>();
        foreach (var dir in Directory.EnumerateDirectories(FixtureRoot).Order(StringComparer.Ordinal))
        {
            data.Add(Path.GetFileName(dir));
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void Overlay_is_the_new_graph_plus_one_ghost_per_removed_element(string fixture)
    {
        var oldText = File.ReadAllText(Path.Combine(FixtureRoot, fixture, "old.mmd"));
        var newText = File.ReadAllText(Path.Combine(FixtureRoot, fixture, "new.mmd"));
        var compared = Compare(oldText, newText);
        var newDiagram = FlowchartParser.Parse(newText);
        var overlay = FlowchartParser.Parse(compared.Overlay!.Mermaid);

        // Everything in the new version is still there, unchanged, with edges at the same indexes.
        foreach (var (id, node) in newDiagram.Nodes)
        {
            Assert.Equal(node.Shape, overlay.Nodes[id].Shape);
            Assert.Equal(node.SubgraphId, overlay.Nodes[id].SubgraphId);
        }

        Assert.Equal(
            newDiagram.Edges.Select(e => (e.Source, e.Target, e.Label, e.Line, e.StartHead, e.EndHead)),
            overlay.Edges.Take(newDiagram.Edges.Count).Select(e => (e.Source, e.Target, e.Label, e.Line, e.StartHead, e.EndHead)));
        Assert.All(newDiagram.Subgraphs.Keys, id => Assert.Contains(id, overlay.Subgraphs.Keys));

        // Plus exactly one ghost per removed element, each classed as a ghost.
        var removed = compared.Diff.Changes.Where(e => e.Change == ChangeKind.Removed).ToList();
        var ghostNodes = overlay.Nodes.Keys.Where(k => k.StartsWith(FlowchartOverlayBuilder.GhostPrefix, StringComparison.Ordinal)).ToList();
        Assert.Equal(removed.Count(e => e.Kind == ElementKind.Node), ghostNodes.Count);
        Assert.All(ghostNodes, id => Assert.Contains(FlowchartOverlayBuilder.GhostClass, overlay.Nodes[id].Classes));
        Assert.Equal(newDiagram.Edges.Count + removed.Count(e => e.Kind == ElementKind.Edge), overlay.Edges.Count);
        Assert.Equal(newDiagram.Subgraphs.Count + removed.Count(e => e.Kind == ElementKind.Subgraph), overlay.Subgraphs.Count);
    }

    [Fact]
    public void Removed_node_stays_inside_its_surviving_subgraph()
    {
        var compared = Compare(
            "flowchart LR\nsubgraph shop[Shop]\n  A[Cart] --> B[Pay]\n  X[Coupon]\nend\nB --> C",
            "flowchart LR\nsubgraph shop[Shop]\n  A[Cart] --> B[Pay]\nend\nB --> C");
        var overlay = FlowchartParser.Parse(compared.Overlay!.Mermaid);

        var ghost = overlay.Nodes[FlowchartOverlayBuilder.GhostPrefix + "X"];
        Assert.Equal("shop", ghost.SubgraphId);
        Assert.Equal("− Coupon", ghost.Label);
    }

    [Fact]
    public void Removed_subgraphs_keep_their_nesting_and_edges_connect_ghosts_to_survivors()
    {
        var compared = Compare(
            """
            flowchart TB
            subgraph legacy[Legacy]
              subgraph batch[Batch]
                J[Nightly job]
              end
              F[Fax]
            end
            API --> J
            J -.->|exports| F
            API --> DB
            """,
            "flowchart TB\nAPI --> DB");
        var overlay = FlowchartParser.Parse(compared.Overlay!.Mermaid);
        var g = FlowchartOverlayBuilder.GhostPrefix;

        Assert.Equal(g + "legacy", overlay.Subgraphs[g + "batch"].ParentId);
        Assert.Equal("− Legacy", overlay.Subgraphs[g + "legacy"].Title);
        Assert.Equal(g + "batch", overlay.Nodes[g + "J"].SubgraphId);
        Assert.Equal(g + "legacy", overlay.Nodes[g + "F"].SubgraphId);

        var ghostEdges = overlay.Edges.Skip(1).ToList();
        Assert.Contains(ghostEdges, e => (e.Source, e.Target) == ("API", g + "J"));
        var exports = Assert.Single(ghostEdges, e => e.Label == "exports");
        Assert.Equal((LineStyle.Dotted, ArrowHead.Arrow), (exports.Line, exports.EndHead));
        Assert.All(ghostEdges, e => Assert.Contains("stroke-dasharray:6 4", e.Style));
    }

    [Fact]
    public void Locate_points_removed_elements_at_their_ghosts_and_others_at_the_new_ids()
    {
        var compared = Compare("flowchart LR\nA --> B\nB --> X", "flowchart LR\nA --> B\nB --> C");
        var overlay = compared.Overlay!;
        ElementDiff Find(ElementKind kind, string id) => compared.Diff.Elements.Single(e => e.Kind == kind && e.Id == id);

        Assert.Equal((FlowchartOverlayBuilder.GhostPrefix + "X", null), overlay.Locate(Find(ElementKind.Node, "X")));
        Assert.Equal(("C", null), overlay.Locate(Find(ElementKind.Node, "C")));
        Assert.Equal(("B->C", 1), overlay.Locate(Find(ElementKind.Edge, "B->C")));
        Assert.Equal(("B->X", 2), overlay.Locate(Find(ElementKind.Edge, "B->X")));
    }

    [Fact]
    public void Ghost_ids_never_collide_with_new_ids()
    {
        var g = FlowchartOverlayBuilder.GhostPrefix;
        var compared = Compare("flowchart LR\nX[Old]", $"flowchart LR\n{g}X[Already taken]");
        var overlay = FlowchartParser.Parse(compared.Overlay!.Mermaid);

        Assert.Equal("Already taken", overlay.Nodes[g + "X"].Label.TrimStart('+', ' '));
        Assert.Equal("− Old", overlay.Nodes[g + "X_"].Label);
    }

    [Fact]
    public void Without_removals_the_overlay_is_the_highlighted_new_side_plus_the_ghost_class()
    {
        var compared = Compare("flowchart LR\nA --> B", "flowchart LR\nA --> B --> C");
        Assert.StartsWith(compared.NewMermaid, compared.Overlay!.Mermaid);
        Assert.DoesNotContain("removed elements", compared.Overlay!.Mermaid);
        Assert.Empty(compared.Overlay!.GhostIds);
    }

    [Theory]
    [InlineData("A --> B")]
    [InlineData("A --- B")]
    [InlineData("A -.-> B")]
    [InlineData("A -.- B")]
    [InlineData("A ==> B")]
    [InlineData("A === B")]
    [InlineData("A ~~~ B")]
    [InlineData("A --o B")]
    [InlineData("A --x B")]
    [InlineData("A <--> B")]
    [InlineData("A o--o B")]
    [InlineData("A x==x B")]
    [InlineData("A -->|\"a \"quoted\" label\"| B")]
    [InlineData("A -. maybe .-> B")]
    public void Edge_statements_round_trip(string statement)
    {
        var original = Assert.Single(FlowchartParser.Parse("flowchart LR\n" + statement).Edges);
        var written = FlowchartSyntax.EdgeStatement("A", "B", original);
        var reparsed = Assert.Single(FlowchartParser.Parse("flowchart LR\n" + written).Edges);

        Assert.Equal(
            (original.Label.Replace("\"", "#quot;"), original.Line, original.StartHead, original.EndHead),
            (reparsed.Label, reparsed.Line, reparsed.StartHead, reparsed.EndHead));
    }
}
