using MerDiff.Core.Diffing;
using MerDiff.Web.Services;
using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Compare;

/// <summary>
/// Shows the diff as two diagrams side by side (pan and zoom synced by default) or, when an overlay
/// is supplied, as one overlay diagram with removed elements as ghosts. Includes zoom buttons and a
/// legend toggle. Parents call <see cref="FocusAsync"/> to jump to a change.
/// </summary>
public partial class DiffViewer
{
    private readonly string _syncId = $"sync-{Guid.NewGuid():N}";
    private readonly string _legendId = $"legend-{Guid.NewGuid():N}";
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
        // The panes are recreated when switching back from overlay, so link them again.
        if (!_linked && !_overlayMode && _old is not null && _new is not null)
        {
            _linked = true;
            await Interop.LinkAsync(_old.Viewport, _new.Viewport, _synced);
        }
    }

    private void SetOverlayMode(bool overlay)
    {
        if (_overlayMode != overlay)
        {
            _overlayMode = overlay;
            _linked = false;
        }
    }

    private ElementReference[] Viewports() =>
        _overlayMode
            ? _overlay is null ? [] : [_overlay.Viewport]
            : _old is null || _new is null ? [] : [_old.Viewport, _new.Viewport];

    private Task ZoomAsync(double factor) => Interop.ZoomAsync(factor, Viewports());

    private Task FitAsync() => Interop.FitAsync(Viewports());

    private async Task OnSyncChangedAsync(ChangeEventArgs e)
    {
        _synced = e.Value is true;
        if (_old is not null)
        {
            await Interop.SetSyncedAsync(_old.Viewport, _synced);
        }
    }
}
