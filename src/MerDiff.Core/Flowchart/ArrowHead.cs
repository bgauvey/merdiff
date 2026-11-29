namespace MerDiff.Core.Flowchart;

/// <summary>The marker at one end of a flowchart edge.</summary>
public enum ArrowHead
{
    /// <summary>No marker.</summary>
    None,

    /// <summary>An arrow: <c>&gt;</c> at the end, or <c>&lt;</c> at the start.</summary>
    Arrow,

    /// <summary>A circle: <c>o</c>.</summary>
    Circle,

    /// <summary>A cross: <c>x</c>.</summary>
    Cross,
}
