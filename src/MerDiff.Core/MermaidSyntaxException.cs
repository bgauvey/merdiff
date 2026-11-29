namespace MerDiff.Core;

/// <summary>
/// Thrown when Mermaid text uses syntax MerDiff doesn't understand. MerDiff reports an error
/// rather than guess, so a diff is never silently wrong.
/// </summary>
public sealed class MermaidSyntaxException : Exception
{
    /// <summary>Creates an exception for a problem at a position in the Mermaid text.</summary>
    /// <param name="reason">What went wrong, without the position.</param>
    /// <param name="line">1-based line number.</param>
    /// <param name="column">1-based column number.</param>
    public MermaidSyntaxException(string reason, int line, int column)
        : base($"Unsupported syntax at line {line}, column {column}: {reason}")
    {
        Reason = reason;
        Line = line;
        Column = column;
    }

    /// <summary>The problem, without the position prefix.</summary>
    public string Reason { get; }

    /// <summary>1-based line number.</summary>
    public int Line { get; }

    /// <summary>1-based column number.</summary>
    public int Column { get; }
}
