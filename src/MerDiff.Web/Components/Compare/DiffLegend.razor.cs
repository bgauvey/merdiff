using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Compare;

/// <summary>
/// The legend for the highlight styles: a swatch, badge and line pattern for each change kind,
/// matching what <see cref="Core.Flowchart.FlowchartHighlighter"/> adds to the diagrams.
/// </summary>
public partial class DiffLegend
{
    /// <summary>True when describing the overlay, where removed elements are faded ghosts.</summary>
    [Parameter]
    public bool Overlay { get; set; }
}
