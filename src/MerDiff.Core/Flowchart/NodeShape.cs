namespace MerDiff.Core.Flowchart;

/// <summary>The shape of a flowchart node, set by the brackets around its label.</summary>
public enum NodeShape
{
    /// <summary><c>A[text]</c></summary>
    Rectangle,

    /// <summary><c>A(text)</c></summary>
    Rounded,

    /// <summary><c>A([text])</c></summary>
    Stadium,

    /// <summary><c>A[[text]]</c></summary>
    Subroutine,

    /// <summary><c>A[(text)]</c></summary>
    Cylinder,

    /// <summary><c>A((text))</c></summary>
    Circle,

    /// <summary><c>A(((text)))</c></summary>
    DoubleCircle,

    /// <summary><c>A&gt;text]</c></summary>
    Asymmetric,

    /// <summary><c>A{text}</c></summary>
    Rhombus,

    /// <summary><c>A{{text}}</c></summary>
    Hexagon,

    /// <summary><c>A[/text/]</c></summary>
    Parallelogram,

    /// <summary><c>A[\text\]</c></summary>
    ParallelogramAlt,

    /// <summary><c>A[/text\]</c></summary>
    Trapezoid,

    /// <summary><c>A[\text/]</c></summary>
    TrapezoidAlt,
}
