namespace MerDiff.Web.Services;

/// <summary>
/// The legend drawn into exported images. Colours and patterns match the on-screen legend
/// (<c>DiffLegend</c>) and the highlights themselves (<c>FlowchartHighlighter</c>, <c>app.css</c>).
/// </summary>
public static class ExportLegend
{
    /// <summary>Returns the legend entries.</summary>
    /// <param name="overlay">True for the overlay, where removed elements are faded ghosts.</param>
    /// <returns>The entries, in display order.</returns>
    public static IReadOnlyList<LegendItem> For(bool overlay) =>
    [
        new("+", "Added", "#15803d", "#16a34a33", ""),
        new("−", overlay ? "Removed (faded)" : "Removed", "#b91c1c", overlay ? "#dc26260f" : "#dc262633", "6 4"),
        new("~", "Modified", "#b45309", "#f59e0b33", "8 3 2 3"),
        new("→", "Renamed", "#1d4ed8", "#2563eb33", ""),
        new("", "Styling only", "#6b7280", "#ffffff", "2 3"),
    ];
}
