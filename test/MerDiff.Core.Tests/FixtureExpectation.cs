namespace MerDiff.Core.Tests;

/// <summary>The contents of a fixture's <c>expected.json</c>.</summary>
internal sealed class FixtureExpectation
{
    /// <summary>Every changed element. Unchanged elements are left out.</summary>
    public List<FixtureExpectedChange> Changes { get; set; } = [];

    /// <summary>Diagram-level property names, such as <c>direction</c> or <c>classDef:hot</c>.</summary>
    public List<string> DiagramChanges { get; set; } = [];
}
