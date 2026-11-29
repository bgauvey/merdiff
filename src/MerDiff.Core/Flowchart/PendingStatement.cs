namespace MerDiff.Core.Flowchart;

/// <summary>
/// A <c>style</c>, <c>class</c>, <c>click</c> or <c>linkStyle</c> statement, kept until the end of
/// parsing so it can refer to nodes, subgraphs or edges declared later in the text.
/// </summary>
/// <param name="Line">1-based line of the statement, for errors.</param>
/// <param name="Column">1-based column of the statement, for errors.</param>
/// <param name="Target">The node ID(s), subgraph ID or link index(es) the statement applies to.</param>
/// <param name="Value">The style text, class names or click action.</param>
internal sealed record PendingStatement(int Line, int Column, string Target, string Value);
