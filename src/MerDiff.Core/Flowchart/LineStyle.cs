namespace MerDiff.Core.Flowchart;

/// <summary>The line style of a flowchart edge.</summary>
public enum LineStyle
{
    /// <summary>A solid line: <c>--&gt;</c> or <c>---</c>.</summary>
    Solid,

    /// <summary>A dotted line: <c>-.-&gt;</c> or <c>-.-</c>.</summary>
    Dotted,

    /// <summary>A thick line: <c>==&gt;</c> or <c>===</c>.</summary>
    Thick,

    /// <summary>An invisible link used only for layout: <c>~~~</c>.</summary>
    Invisible,
}
