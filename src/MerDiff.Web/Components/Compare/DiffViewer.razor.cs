using MerDiff.Core.Diffing;
using MerDiff.Web.Services;
using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Compare;

/// <summary>
/// Shows the diff as two diagrams side by side (pan and zoom synced by default) or, when an overlay
/// is supplied, as one overlay diagram with removed elements as ghosts, with an optional legend.
/// The app toolbar drives it through the public methods (via the result view).
/// </summary>
public partial class DiffViewer
{
    private MermaidView? _old;
    private MermaidView? _new;
    private MermaidView? _overlay;
    private bool _overlayMode;
    private bool _synced = true;
    private bool _showLegend = true;
    private bool _linked;

    /// <summary>The interop service that pans, zooms and focuses the diagrams.</summary>
    [Inject]
    public required MermaidInterop Interop { get; set; }

    /// <summary>Mermaid text for the old (left) pane.</summary>
    [Parameter, EditorRequired]
    public string OldSource { get; set; } = "";

    /// <summary>Mermaid text for the new (right) pane.</summary>
    [Parameter, EditorRequired]
    public string NewSource { get; set; } = "";

    /// <summary>Sequence diagram highlights for the old pane, or null.</summary>
    [Parameter]
    public IReadOnlyList<SvgMark>? OldMarks { get; set; }

    /// <summary>Sequence diagram highlights for the new pane, or null.</summary>
    [Parameter]
    public IReadOnlyList<SvgMark>? NewMarks { get; set; }

    /// <summary>The overlay diagram, or null to offer side by side only.</summary>
    [Parameter]
    public OverlayDiagram? Overlay { get; set; }

    /// <summary>Whether the diagrams carry highlights, so the legend applies. False for unhighlighted fallbacks.</summary>
    [Parameter]
    public bool ShowHighlightLegend { get; set; } = true;

    /// <summary>Whether the overlay is showing.</summary>
    public bool IsOverlay => _overlayMode;

    /// <summary>Whether side-by-side pan and zoom are synced.</summary>
    public bool IsSynced => _synced;

    /// <summary>Whether the legend is showing.</summary>
    public bool IsLegendVisible => _showLegend && ShowHighlightLegend;

    /// <summary>Shows the overlay or the side-by-side view.</summary>
    /// <param name="overlay">True for the overlay; ignored when there is no overlay.</param>
    public void SetOverlay(bool overlay)
    {
        overlay &= Overlay is not null;
        if (_overlayMode != overlay)
        {
            _overlayMode = overlay;
            _linked = false; // the side-by-side panes are recreated, so link them again after rendering
            StateHasChanged();
        }
    }

    /// <summary>Shows or hides the legend.</summary>
    /// <param name="visible">Whether to show it.</param>
    public void SetLegendVisible(bool visible)
    {
        _showLegend = visible;
        StateHasChanged();
    }

    /// <summary>Turns side-by-side pan and zoom sync on or off.</summary>
    /// <param name="synced">Whether to sync.</param>
    /// <returns>A task that completes when the setting is applied.</returns>
    public async Task SetSyncedAsync(bool synced)
    {
        _synced = synced;
        if (_old is not null)
        {
            await Interop.SetSyncedAsync(_old.Viewport, _synced);
        }
    }

    /// <summary>Zooms the shown diagrams around their centres.</summary>
    /// <param name="factor">The zoom factor; above 1 zooms in.</param>
    /// <returns>A task that completes when the diagrams have zoomed.</returns>
    public Task ZoomAsync(double factor) => Interop.ZoomAsync(factor, Viewports());

    /// <summary>Fits the shown diagrams to their panes.</summary>
    /// <returns>A task that completes when the diagrams have been fitted.</returns>
    public Task FitAsync() => Interop.FitAsync(Viewports());

    /// <summary>Pans and zooms to the element and pulses it: in each pane side by side, or at its place in the overlay.</summary>
    /// <param name="element">The changed element to show.</param>
    /// <returns>A task that completes when the view has moved.</returns>
    public async Task FocusAsync(ElementDiff element)
    {
        if (_overlayMode)
        {
            if (_overlay is not null && Overlay?.Locate(element) is ({ } id, var edgeIndex))
            {
                await Interop.FocusAsync(_overlay.Viewport, element.Kind, id, edgeIndex);
            }

            return;
        }

        if (_old is not null && element.OldId is not null)
        {
            await Interop.FocusAsync(_old.Viewport, element.Kind, element.OldId, element.OldIndex);
        }

        if (_new is not null && element.NewId is not null)
        {
            await Interop.FocusAsync(_new.Viewport, element.Kind, element.NewId, element.NewIndex);
        }
    }

    /// <summary>Exports what is shown (both panes side by side, or the overlay) as an image download, with the legend.</summary>
    /// <param name="format"><c>svg</c> or <c>png</c>.</param>
    /// <param name="fileName">The download's file name.</param>
    /// <param name="title">A line of text across the top of the image.</param>
    /// <returns>Null on success, otherwise an error message.</returns>
    public Task<string?> ExportImageAsync(string format, string fileName, string title)
    {
        var labels = _overlayMode ? new[] { "Overlay" } : ["Old", "New"];
        var legend = ShowHighlightLegend ? ExportLegend.For(_overlayMode) : [];
        return Interop.ExportImageAsync(Viewports(), labels, legend, title, fileName, format);
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (Overlay is null)
        {
            _overlayMode = false;
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_linked && !_overlayMode && _old is not null && _new is not null)
        {
            _linked = true;
            await Interop.LinkAsync(_old.Viewport, _new.Viewport, _synced);
        }
    }

    private ElementReference[] Viewports() =>
        _overlayMode
            ? _overlay is null ? [] : [_overlay.Viewport]
            : _old is null || _new is null ? [] : [_old.Viewport, _new.Viewport];
}
