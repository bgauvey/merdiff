using MerDiff.Core.Diffing;
using MerDiff.Core.Flowchart;

namespace MerDiff.Core.Tests;

/// <summary>Tests for the Mermaid source emitter that adds highlight styling.</summary>
public class FlowchartHighlighterTests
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
    public void Highlighting_never_changes_the_graph(string fixture)
    {
        var oldText = File.ReadAllText(Path.Combine(FixtureRoot, fixture, "old.mmd"));
        var newText = File.ReadAllText(Path.Combine(FixtureRoot, fixture, "new.mmd"));
        var compared = Compare(oldText, newText);

        AssertSameGraph(FlowchartParser.Parse(oldText), FlowchartParser.Parse(compared.OldMermaid));
        AssertSameGraph(FlowchartParser.Parse(newText), FlowchartParser.Parse(compared.NewMermaid));
    }

    [Fact]
    public void Old_side_marks_removed_and_new_side_marks_added()
    {
        var compared = Compare(
            "flowchart TD\nA[Order] --> B[Pay]\nB --> X[Fax receipt]",
            "flowchart TD\nA[Order] --> B[Pay]\nB --> D(Deliver)");

        var oldSide = FlowchartParser.Parse(compared.OldMermaid);
        Assert.Contains(FlowchartHighlighter.RemovedClass, oldSide.Nodes["X"].Classes);
        Assert.Equal("− Fax receipt", oldSide.Nodes["X"].Label);
        Assert.Contains("stroke-dasharray:6 4", oldSide.Edges[1].Style);
        Assert.Empty(oldSide.Nodes["A"].Classes);
        Assert.Equal("", oldSide.Edges[0].Style);

        var newSide = FlowchartParser.Parse(compared.NewMermaid);
        Assert.Contains(FlowchartHighlighter.AddedClass, newSide.Nodes["D"].Classes);
        Assert.Equal("+ Deliver", newSide.Nodes["D"].Label);
        Assert.Equal(NodeShape.Rounded, newSide.Nodes["D"].Shape);
        Assert.Contains("stroke:#15803d", newSide.Edges[1].Style);
    }

    [Fact]
    public void Renamed_and_modified_nodes_are_marked_on_both_sides()
    {
        var compared = Compare(
            "flowchart LR\nA[Login] --> B[Home]",
            "flowchart LR\nauth[Login] --> B[Dashboard]");

        var oldSide = FlowchartParser.Parse(compared.OldMermaid);
        var newSide = FlowchartParser.Parse(compared.NewMermaid);
        Assert.Equal("→ Login", oldSide.Nodes["A"].Label);
        Assert.Equal("→ Login", newSide.Nodes["auth"].Label);
        Assert.Contains(FlowchartHighlighter.RenamedClass, newSide.Nodes["auth"].Classes);
        Assert.Equal("~ Home", oldSide.Nodes["B"].Label);
        Assert.Equal("~ Dashboard", newSide.Nodes["B"].Label);
        Assert.Contains(FlowchartHighlighter.ModifiedClass, oldSide.Nodes["B"].Classes);
    }

    [Fact]
    public void Styling_changes_get_a_class_but_no_badge()
    {
        var compared = Compare("flowchart LR\nA --> B", "flowchart LR\nA:::hot --> B");
        var newSide = FlowchartParser.Parse(compared.NewMermaid);
        Assert.Equal("A", newSide.Nodes["A"].Label);
        Assert.Contains(FlowchartHighlighter.StyleChangedClass, newSide.Nodes["A"].Classes);
    }

    [Fact]
    public void Labels_with_quotes_are_escaped()
    {
        var compared = Compare("flowchart LR\nA", "flowchart LR\nA\nB[Say \"hi\"]");
        Assert.Contains("B[\"+ Say #quot;hi#quot;\"]", compared.NewMermaid);
    }

    [Fact]
    public void Subgraphs_are_classed_unless_their_id_has_spaces()
    {
        var compared = Compare(
            "flowchart LR\nA",
            "flowchart LR\nsubgraph api[API]\nB\nend\nsubgraph Data store\nC\nend");
        var newSide = FlowchartParser.Parse(compared.NewMermaid);
        Assert.Contains(FlowchartHighlighter.AddedClass, newSide.Subgraphs["api"].Classes);
        Assert.Empty(newSide.Subgraphs["Data store"].Classes);
    }

    [Fact]
    public void Original_text_is_kept_and_highlights_follow_the_marker()
    {
        const string text = "---\ntitle: T\n---\nflowchart LR\n  A --> B\n\n\n";
        var compared = Compare(text, text);
        Assert.StartsWith("---\ntitle: T\n---\nflowchart LR\n  A --> B\n" + FlowchartHighlighter.Marker, compared.OldMermaid);
        Assert.DoesNotContain("\nclass ", compared.NewMermaid);
        Assert.DoesNotContain("linkStyle", compared.NewMermaid);
    }

    private static void AssertSameGraph(FlowchartDiagram expected, FlowchartDiagram actual)
    {
        Assert.Equal(expected.Direction, actual.Direction);
        Assert.Equal(expected.Nodes.Keys.Order(), actual.Nodes.Keys.Order());
        foreach (var (id, node) in expected.Nodes)
        {
            Assert.Equal(node.Shape, actual.Nodes[id].Shape);
            Assert.Equal(node.SubgraphId, actual.Nodes[id].SubgraphId);
        }

        Assert.Equal(
            expected.Edges.Select(e => (e.Source, e.Target, e.Label, e.Line, e.StartHead, e.EndHead)),
            actual.Edges.Select(e => (e.Source, e.Target, e.Label, e.Line, e.StartHead, e.EndHead)));
        Assert.Equal(
            expected.Subgraphs.Values.Select(s => (s.Id, s.Title, s.ParentId)).OrderBy(s => s.Id),
            actual.Subgraphs.Values.Select(s => (s.Id, s.Title, s.ParentId)).OrderBy(s => s.Id));
    }
}
