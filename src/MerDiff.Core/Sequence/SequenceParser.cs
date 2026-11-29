namespace MerDiff.Core.Sequence;

/// <summary>
/// Parses the supported subset of Mermaid sequence diagram syntax into a <see cref="SequenceDiagram"/>.
/// Anything outside the subset throws <see cref="MermaidSyntaxException"/> instead of being guessed at.
/// </summary>
/// <remarks>
/// Supported: the <c>sequenceDiagram</c> header; YAML front matter and <c>%%</c> comments (ignored);
/// statements split by newlines or <c>;</c>; <c>participant</c> and <c>actor</c> with <c>as</c> aliases;
/// <c>box</c> … <c>end</c>; messages with every arrow (<c>-&gt;</c>, <c>--&gt;</c>, <c>-&gt;&gt;</c>,
/// <c>--&gt;&gt;</c>, <c>&lt;&lt;-&gt;&gt;</c>, <c>&lt;&lt;--&gt;&gt;</c>, <c>-x</c>, <c>--x</c>, <c>-)</c>,
/// <c>--)</c>) and <c>+</c>/<c>-</c> activation shorthand; <c>activate</c>/<c>deactivate</c>; notes
/// (<c>left of</c>, <c>right of</c>, <c>over</c>); <c>loop</c>, <c>alt</c>/<c>else</c>, <c>opt</c>,
/// <c>par</c>/<c>and</c>, <c>critical</c>/<c>option</c>, <c>break</c> and <c>rect</c> blocks;
/// <c>autonumber</c>, <c>title</c>, <c>accTitle</c> and single-line <c>accDescr</c>.
/// Not yet supported: <c>create</c>/<c>destroy</c>, <c>@{ … }</c> participant metadata,
/// <c>link</c>/<c>links</c>/<c>properties</c>/<c>details</c>, and <c>par_over</c>.
/// </remarks>
public static class SequenceParser
{
    /// <summary>Parses Mermaid sequence diagram text.</summary>
    /// <param name="text">The full diagram text, including the <c>sequenceDiagram</c> header.</param>
    /// <returns>The parsed diagram.</returns>
    /// <exception cref="MermaidSyntaxException">The text uses syntax outside the supported subset, or is invalid.</exception>
    public static SequenceDiagram Parse(string text) => new SequenceParserState(text).Run();
}
