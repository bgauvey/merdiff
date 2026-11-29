namespace MerDiff.Core.Flowchart;

/// <summary>A parsed link token, before it is expanded into edges between node groups.</summary>
/// <param name="Line">The line style.</param>
/// <param name="Start">The marker at the source end.</param>
/// <param name="End">The marker at the target end.</param>
/// <param name="Label">The normalized label, or empty.</param>
internal readonly record struct LinkSpec(LineStyle Line, ArrowHead Start, ArrowHead End, string Label);
