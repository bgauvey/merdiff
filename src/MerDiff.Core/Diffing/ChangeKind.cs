namespace MerDiff.Core.Diffing;

/// <summary>How an element changed between the old and new versions.</summary>
public enum ChangeKind
{
    /// <summary>The element is the same in both versions.</summary>
    Unchanged,

    /// <summary>The element exists only in the new version.</summary>
    Added,

    /// <summary>The element exists only in the old version.</summary>
    Removed,

    /// <summary>A structural property changed (label, shape, arrow, subgraph, …).</summary>
    Modified,

    /// <summary>The ID changed but the element was matched by its exact, unique label.</summary>
    Renamed,

    /// <summary>Only styling changed (classes, <c>style</c>, <c>linkStyle</c>, <c>click</c>).</summary>
    StyleChanged,
}
