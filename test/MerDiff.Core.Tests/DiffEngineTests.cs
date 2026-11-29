using MerDiff.Core.Diffing;

namespace MerDiff.Core.Tests;

public class DiffEngineTests
{
    [Fact]
    public void Identical_flowcharts_have_no_differences()
    {
        var outcome = DiffEngine.Compare("flowchart LR\nA --> B", "graph LR\n  A-->B\n");
        var diff = Assert.IsType<DiffOutcome.Compared>(outcome).Diff;
        Assert.False(diff.HasDifferences);
        Assert.Equal(3, diff.Elements.Count); // two nodes and one edge, all unchanged
    }

    [Fact]
    public void Edge_diffs_carry_declaration_indexes_for_linkStyle()
    {
        var outcome = DiffEngine.Compare("flowchart LR\nA --> B\nB --> C", "flowchart LR\nB --> C\nA --> B");
        var diff = Assert.IsType<DiffOutcome.Compared>(outcome).Diff;
        var ab = diff.Elements.Single(e => e.Kind == ElementKind.Edge && e.Id == "A->B");
        Assert.Equal((0, 1), (ab.OldIndex, ab.NewIndex));
    }

    [Theory]
    [InlineData("sequenceDiagram\nA->>B: hi", "sequenceDiagram\nA->>B: hello", DiagramType.Sequence)]
    [InlineData("classDiagram\nA <|-- B", "classDiagram\nA <|-- C", DiagramType.Class)]
    [InlineData("pie\n\"a\": 1", "pie\n\"a\": 2", DiagramType.Other)]
    public void Unsupported_types_fall_back(string oldText, string newText, DiagramType type)
    {
        var fallback = Assert.IsType<DiffOutcome.Fallback>(DiffEngine.Compare(oldText, newText));
        Assert.Equal(FallbackReason.UnsupportedType, fallback.Reason);
        Assert.Equal(type, fallback.OldType);
    }

    [Fact]
    public void Different_types_fall_back()
    {
        var fallback = Assert.IsType<DiffOutcome.Fallback>(
            DiffEngine.Compare("flowchart LR\nA-->B", "sequenceDiagram\nA->>B: hi"));
        Assert.Equal(FallbackReason.DifferentTypes, fallback.Reason);
        Assert.Contains("'flowchart' and 'sequenceDiagram'", fallback.Message);
    }

    [Fact]
    public void Syntax_errors_fall_back_and_name_the_side_and_line()
    {
        var fallback = Assert.IsType<DiffOutcome.Fallback>(
            DiffEngine.Compare("flowchart LR\nA-->B", "flowchart LR\nA-->B\nB@{ shape: circle }"));
        Assert.Equal(FallbackReason.SyntaxError, fallback.Reason);
        Assert.Equal(DiffSide.New, fallback.Side);
        Assert.Equal(3, fallback.Error!.Line);
        Assert.Contains("new version", fallback.Message);
    }

    [Theory]
    [InlineData("", DiagramType.Unknown)]
    [InlineData("%% only a comment", DiagramType.Unknown)]
    [InlineData("---\ntitle: x\n---\n%%{init: {}}%%\nflowchart TD\nA", DiagramType.Flowchart)]
    [InlineData("stateDiagram-v2\n[*] --> A", DiagramType.State)]
    [InlineData("erDiagram\nA ||--o{ B : has", DiagramType.EntityRelationship)]
    public void Detects_diagram_type(string text, DiagramType expected)
    {
        Assert.Equal(expected, DiagramTypeDetector.Detect(text).Type);
    }
}
