namespace MerDiff.Core.Tests;

/// <summary>One expected element change in a fixture's <c>expected.json</c>.</summary>
internal sealed class FixtureExpectedChange
{
    /// <summary>node, edge or subgraph.</summary>
    public string Element { get; set; } = "";

    /// <summary>New ID, or old ID for removed elements. Edges use <c>A->B</c> (<c>A->B#1</c> for duplicates).</summary>
    public string Id { get; set; } = "";

    /// <summary>Only when the old ID differs (renames, or edges whose endpoint was renamed).</summary>
    public string? OldId { get; set; }

    /// <summary>added, removed, modified, renamed or styleChanged.</summary>
    public string Change { get; set; } = "";

    /// <summary>Names of the changed properties.</summary>
    public List<string> Properties { get; set; } = [];
}
