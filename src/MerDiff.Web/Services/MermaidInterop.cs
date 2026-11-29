using MerDiff.Core.Diffing;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace MerDiff.Web.Services;

/// <summary>
/// Calls the <c>wwwroot/js/merdiff.js</c> module: renders Mermaid into pan/zoom viewports, links
/// two viewports for synced pan and zoom, and focuses diagram elements. One instance per circuit.
/// </summary>
public sealed class MermaidInterop : IAsyncDisposable
{
    private readonly Lazy<Task<IJSObjectReference>> _module;

    /// <summary>Creates the interop wrapper; the module is imported on first use.</summary>
    /// <param name="js">The circuit's JS runtime.</param>
    public MermaidInterop(IJSRuntime js) =>
        _module = new(() => js.InvokeAsync<IJSObjectReference>("import", "./js/merdiff.js").AsTask());

    /// <summary>Renders Mermaid text into a viewport and fits it to the viewport.</summary>
    /// <param name="viewport">The viewport element; its first child is the stage the SVG goes into.</param>
    /// <param name="source">The Mermaid text.</param>
    /// <returns>Null on success, otherwise Mermaid's error message.</returns>
    public async Task<string?> RenderAsync(ElementReference viewport, string source) =>
        await (await _module.Value).InvokeAsync<string?>("render", viewport, source);

    /// <summary>Highlights changed elements in a rendered sequence diagram.</summary>
    /// <param name="viewport">The viewport showing the diagram.</param>
    /// <param name="marks">The elements to highlight.</param>
    /// <returns>How many marks were found in the diagram and applied.</returns>
    public async Task<int> MarkSequenceAsync(ElementReference viewport, IReadOnlyList<SvgMark> marks) =>
        await (await _module.Value).InvokeAsync<int>("markSequence", viewport, marks);

    /// <summary>Exports the diagrams in the given viewports as one SVG or PNG image and downloads it.</summary>
    /// <param name="viewports">The panes to include, left to right.</param>
    /// <param name="labels">A caption per pane, such as "Old" and "New".</param>
    /// <param name="legend">The legend to draw, or empty for none.</param>
    /// <param name="title">A line of text across the top of the image.</param>
    /// <param name="fileName">The download's file name.</param>
    /// <param name="format"><c>svg</c> or <c>png</c>.</param>
    /// <returns>Null on success, otherwise an error message.</returns>
    public async Task<string?> ExportImageAsync(
        IReadOnlyList<ElementReference> viewports, IReadOnlyList<string> labels, IReadOnlyList<LegendItem> legend,
        string title, string fileName, string format) =>
        await (await _module.Value).InvokeAsync<string?>("exportImage", viewports, labels, legend, title, fileName, format);

    /// <summary>Downloads text as a file.</summary>
    /// <param name="fileName">The download's file name.</param>
    /// <param name="text">The file content.</param>
    /// <param name="mimeType">The content type, such as <c>text/markdown</c>.</param>
    /// <returns>A task that completes when the download has started.</returns>
    public async Task DownloadTextAsync(string fileName, string text, string mimeType) =>
        await (await _module.Value).InvokeVoidAsync("downloadText", fileName, text, mimeType);

    /// <summary>Links two viewports so panning or zooming one moves the other while sync is on.</summary>
    /// <param name="a">The first viewport.</param>
    /// <param name="b">The second viewport.</param>
    /// <param name="synced">Whether sync starts on.</param>
    /// <returns>A task that completes when the viewports are linked.</returns>
    public async Task LinkAsync(ElementReference a, ElementReference b, bool synced) =>
        await (await _module.Value).InvokeVoidAsync("link", a, b, synced);

    /// <summary>Turns pan and zoom sync on or off for a linked pair.</summary>
    /// <param name="viewport">Either viewport of the pair.</param>
    /// <param name="synced">Whether to sync.</param>
    /// <returns>A task that completes when the setting is applied.</returns>
    public async Task SetSyncedAsync(ElementReference viewport, bool synced) =>
        await (await _module.Value).InvokeVoidAsync("setSynced", viewport, synced);

    /// <summary>Zooms each viewport around its centre.</summary>
    /// <param name="factor">The zoom factor; above 1 zooms in.</param>
    /// <param name="viewports">The viewports to zoom.</param>
    /// <returns>A task that completes when the viewports are zoomed.</returns>
    public async Task ZoomAsync(double factor, params ElementReference[] viewports) =>
        await (await _module.Value).InvokeVoidAsync("zoomAll", viewports, factor);

    /// <summary>Fits each viewport's diagram to the viewport.</summary>
    /// <param name="viewports">The viewports to fit.</param>
    /// <returns>A task that completes when the viewports are fitted.</returns>
    public async Task FitAsync(params ElementReference[] viewports) =>
        await (await _module.Value).InvokeVoidAsync("fitAll", viewports);

    /// <summary>Pans and zooms a viewport to centre one element, then pulses it.</summary>
    /// <param name="viewport">The viewport showing the element.</param>
    /// <param name="kind">Whether the element is a node, edge or subgraph.</param>
    /// <param name="id">The node or subgraph ID on that side.</param>
    /// <param name="edgeIndex">For edges, the declaration index on that side.</param>
    /// <returns>True when the element was found in the rendered diagram.</returns>
    public async Task<bool> FocusAsync(ElementReference viewport, ElementKind kind, string id, int? edgeIndex) =>
        await (await _module.Value).InvokeAsync<bool>("focus", viewport, kind.ToString().ToLowerInvariant(), id, edgeIndex);

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_module.IsValueCreated)
        {
            try
            {
                await (await _module.Value).DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // The circuit is already gone; nothing to release.
            }
        }
    }
}
