using MerDiff.Core.Diffing;
using MerDiff.Web.Services;
using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Compare;

/// <summary>
/// Shows the old and new diagrams side by side, with zoom buttons, a pan/zoom sync switch (on by
/// default) and a legend toggle. Parents call <see cref="FocusAsync"/> to jump to a change.
/// </summary>
public partial class SideBySideView
{
    private readonly string _syncId = $"sync-{Guid.NewGuid():N}";
    private readonly string _legendId = $"legend-{Guid.NewGuid():N}";
    private MermaidView? _old;
    private MermaidView? _new;
    private bool _synced = true;
    private bool _showLegend = true;
    private bool _linked;

    /// <summary>The interop service that pans, zooms and focuses the panes.</summary>
    [Inject]
    public required MermaidInterop Interop { get; set; }

    /// <summary>Mermaid text for the old (left) pane.</summary>
    [Parameter, EditorRequired]
    public string OldSource { get; set; } = "";

    /// <summary>Mermaid text for the new (right) pane.</summary>
    [Parameter, EditorRequired]
    public string NewSource { get; set; } = "";

    /// <summary>Whether the diagrams carry highlights, so the legend applies. False for unhighlighted fallbacks.</summary>
    [Parameter]
    public bool ShowHighlightLegend { get; set; } = true;

    /// <summary>Pans and zooms each pane to the element, as it exists on that side, and pulses it.</summary>
    /// <param name="element">The changed element to show.</param>
    /// <returns>A task that completes when both panes have moved.</returns>
    public async Task FocusAsync(ElementDiff element)
    {
        if (_old is null || _new is null)
        {
            return;
        }

        if (element.OldId is not null)
        {
            await Interop.FocusAsync(_old.Viewport, element.Kind, element.OldId, element.OldIndex);
        }

        if (element.NewId is not null)
        {
            await Interop.FocusAsync(_new.Viewport, element.Kind, element.NewId, element.NewIndex);
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_linked && _old is not null && _new is not null)
        {
            _linked = true;
            await Interop.LinkAsync(_old.Viewport, _new.Viewport, _synced);
        }
    }

    private async Task ZoomAsync(double factor)
    {
        if (_old is not null && _new is not null)
        {
            await Interop.ZoomAsync(factor, _old.Viewport, _new.Viewport);
        }
    }

    private async Task FitAsync()
    {
        if (_old is not null && _new is not null)
        {
            await Interop.FitAsync(_old.Viewport, _new.Viewport);
        }
    }

    private async Task OnSyncChangedAsync(ChangeEventArgs e)
    {
        _synced = e.Value is true;
        if (_old is not null)
        {
            await Interop.SetSyncedAsync(_old.Viewport, _synced);
        }
    }
}
