namespace MerDiff.Web.Services;

/// <summary>One legend entry drawn into exported images, passed to <c>merdiff.js</c>.</summary>
/// <param name="Symbol">The badge, such as <c>+</c>.</param>
/// <param name="Label">The text, such as "Added".</param>
/// <param name="Stroke">The border colour.</param>
/// <param name="Fill">The fill colour.</param>
/// <param name="Dash">An SVG <c>stroke-dasharray</c>, or empty for a solid border.</param>
public sealed record LegendItem(string Symbol, string Label, string Stroke, string Fill, string Dash);
