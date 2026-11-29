namespace MerDiff.Core.Text;

/// <summary>How a line in a <see cref="LineDiff"/> result relates to the two versions.</summary>
public enum LineDiffKind
{
    /// <summary>The line is in both versions.</summary>
    Same,

    /// <summary>The line is only in the old version.</summary>
    Removed,

    /// <summary>The line is only in the new version.</summary>
    Added,
}
