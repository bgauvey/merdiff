using System.Text.RegularExpressions;

namespace MerDiff.Core.Flowchart;

/// <summary>A cursor over one statement, used for position-accurate errors.</summary>
internal sealed class StatementScanner
{
    private readonly int _column;

    /// <summary>Creates a scanner over one statement.</summary>
    /// <param name="text">The statement text.</param>
    /// <param name="line">1-based line the statement is on.</param>
    /// <param name="column">1-based column where the statement starts.</param>
    public StatementScanner(string text, int line, int column)
    {
        Text = text;
        Line = line;
        _column = column;
    }

    /// <summary>The statement text.</summary>
    public string Text { get; }

    /// <summary>0-based position within <see cref="Text"/>.</summary>
    public int Pos { get; set; }

    /// <summary>1-based line the statement is on.</summary>
    public int Line { get; }

    /// <summary>True when the whole statement has been read.</summary>
    public bool AtEnd => Pos >= Text.Length;

    /// <summary>The current character, or <c>'\0'</c> at the end.</summary>
    public char Peek => AtEnd ? '\0' : Text[Pos];

    /// <summary>Up to 20 characters from the current position, for error messages.</summary>
    public string Upcoming => Text.Length - Pos <= 20 ? Text[Pos..] : Text.Substring(Pos, 20) + "…";

    /// <summary>Advances past any whitespace.</summary>
    public void SkipWhitespace()
    {
        while (!AtEnd && char.IsWhiteSpace(Text[Pos]))
        {
            Pos++;
        }
    }

    /// <summary>Checks whether the text at the current position starts with <paramref name="s"/>.</summary>
    /// <param name="s">The text to look for.</param>
    /// <returns>True on an ordinal match.</returns>
    public bool StartsWith(string s) => string.CompareOrdinal(Text, Pos, s, 0, s.Length) == 0;

    /// <summary>Matches a <c>\G</c>-anchored regex at the current position and advances past it on success.</summary>
    /// <param name="regex">A regex anchored with <c>\G</c>.</param>
    /// <returns>The match, successful or not.</returns>
    public Match Match(Regex regex)
    {
        var m = regex.Match(Text, Pos);
        if (m.Success)
        {
            Pos += m.Length;
        }

        return m;
    }

    /// <summary>Creates an error at the current position.</summary>
    /// <param name="reason">What went wrong.</param>
    /// <returns>The exception to throw.</returns>
    public MermaidSyntaxException Error(string reason) => new(reason, Line, _column + Pos);
}
