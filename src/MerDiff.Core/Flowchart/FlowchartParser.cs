namespace MerDiff.Core.Flowchart;

/// <summary>
/// Parses the supported subset of Mermaid flowchart syntax into a <see cref="FlowchartDiagram"/>.
/// Anything outside the subset throws <see cref="MermaidSyntaxException"/> instead of being guessed at.
/// </summary>
/// <remarks>
/// Supported: <c>flowchart</c>/<c>graph</c> header and direction; YAML front matter and <c>%%</c>
/// comments/directives (ignored); statements split by newlines or <c>;</c>; node shapes
/// (<c>[ ] ( ) ([ ]) [[ ]] [( )] (( )) ((( ))) &gt; ] { } {{ }} [/ /] [\ \] [/ \] [\ /]</c>), quoted
/// and markdown-string labels; chains (<c>A --&gt; B --&gt; C</c>) and <c>&amp;</c> groups; solid, dotted,
/// thick and invisible links with an arrow, circle or cross head at the end, or matching heads at
/// both ends (<c>&lt;--&gt;</c>, <c>o--o</c>, <c>x--x</c>); as in Mermaid, an unpaired leading head
/// character is ignored (<c>A &lt;--- B</c> has no heads); link labels as
/// <c>|text|</c> or inline (<c>-- text --&gt;</c>, <c>-. text .-&gt;</c>, <c>== text ==&gt;</c>); nested
/// subgraphs with titles and <c>direction</c>; <c>classDef</c>, <c>class</c>, <c>:::</c>, <c>style</c>,
/// <c>linkStyle</c>, <c>click</c>, <c>accTitle</c>, single-line <c>accDescr</c>.
/// Not yet supported: <c>@{ … }</c> node/edge metadata, edge IDs, multi-line labels and <c>accDescr { }</c>.
/// </remarks>
public static class FlowchartParser
{
    /// <summary>Parses Mermaid flowchart text.</summary>
    /// <param name="text">The full diagram text, including the <c>flowchart</c> or <c>graph</c> header.</param>
    /// <returns>The parsed diagram.</returns>
    /// <exception cref="MermaidSyntaxException">The text uses syntax outside the supported subset, or is invalid.</exception>
    public static FlowchartDiagram Parse(string text) => new FlowchartParserState(text).Run();
}
