using MerDiff.Web.Services;
using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Compare;

/// <summary>One diagram pane: renders Mermaid text with the bundled Mermaid.js inside a pan/zoom viewport.</summary>
public partial class MermaidView
{
    private string? _renderedSource;
    private string? _error;

    /// <summary>The interop service that renders and moves the diagram.</summary>
    [Inject]
    public required MermaidInterop Interop { get; set; }

    /// <summary>The caption above the pane, such as "Old".</summary>
    [Parameter, EditorRequired]
    public string Label { get; set; } = "";

    /// <summary>The Mermaid text to render.</summary>
    [Parameter, EditorRequired]
    public string Source { get; set; } = "";

    /// <summary>True for a taller viewport, used when one diagram fills the width.</summary>
    [Parameter]
    public bool Tall { get; set; }

    /// <summary>Sequence diagram highlights to draw onto the SVG after each render, or null.</summary>
    [Parameter]
    public IReadOnlyList<SvgMark>? Marks { get; set; }

    /// <summary>Raised after each render, with Mermaid's error message or null on success.</summary>
    [Parameter]
    public EventCallback<string?> Rendered { get; set; }

    /// <summary>The viewport element, used to pan, zoom and focus this pane.</summary>
    public ElementReference Viewport { get; private set; }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (Source == _renderedSource)
        {
            return;
        }

        _renderedSource = Source;
        var error = await Interop.RenderAsync(Viewport, Source);
        if (error is null && Marks is { Count: > 0 } marks)
        {
            await Interop.MarkSequenceAsync(Viewport, marks);
        }

        if (error != _error)
        {
            _error = error;
            StateHasChanged();
        }

        await Rendered.InvokeAsync(error);
    }
}
