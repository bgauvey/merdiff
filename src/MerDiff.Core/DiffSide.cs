namespace MerDiff.Core;

/// <summary>Which of the two versions being compared.</summary>
public enum DiffSide
{
    /// <summary>The old (left, base) version.</summary>
    Old,

    /// <summary>The new (right, head) version.</summary>
    New,
}
