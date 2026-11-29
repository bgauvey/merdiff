namespace MerDiff.Web.Services;

/// <summary>
/// The diagram commands the app toolbar can run against the comparison currently on screen.
/// Implemented by the result view and registered with <see cref="DiffCommands"/>.
/// </summary>
public interface IDiffCommandTarget
{
    /// <summary>Whether an overlay view is available (flowcharts only).</summary>
    bool CanOverlay { get; }

    /// <summary>Whether the overlay is showing instead of side by side.</summary>
    bool IsOverlay { get; }

    /// <summary>Whether side-by-side pan and zoom are synced.</summary>
    bool IsSynced { get; }

    /// <summary>Whether the diagrams carry highlights, so a legend applies.</summary>
    bool HasLegend { get; }

    /// <summary>Whether the legend is showing.</summary>
    bool IsLegendVisible { get; }

    /// <summary>Whether the result can be exported (a semantic diff, not a fallback).</summary>
    bool CanExport { get; }

    /// <summary>A short summary for the status bar, such as "9 changes", or null.</summary>
    string? StatusText { get; }

    /// <summary>Shows the overlay or the side-by-side view.</summary>
    /// <param name="overlay">True for the overlay.</param>
    /// <returns>A task that completes when the view has switched.</returns>
    Task SetOverlayAsync(bool overlay);

    /// <summary>Zooms the shown diagrams around their centres.</summary>
    /// <param name="factor">The zoom factor; above 1 zooms in.</param>
    /// <returns>A task that completes when the diagrams have zoomed.</returns>
    Task ZoomAsync(double factor);

    /// <summary>Fits the shown diagrams to their panes.</summary>
    /// <returns>A task that completes when the diagrams have been fitted.</returns>
    Task FitAsync();

    /// <summary>Turns side-by-side pan and zoom sync on or off.</summary>
    /// <param name="synced">Whether to sync.</param>
    /// <returns>A task that completes when the setting is applied.</returns>
    Task SetSyncedAsync(bool synced);

    /// <summary>Shows or hides the legend.</summary>
    /// <param name="visible">Whether to show it.</param>
    void SetLegendVisible(bool visible);

    /// <summary>Exports the result.</summary>
    /// <param name="format"><c>svg</c>, <c>png</c> or <c>md</c>.</param>
    /// <returns>A task that completes when the download has started.</returns>
    Task ExportAsync(string format);
}
