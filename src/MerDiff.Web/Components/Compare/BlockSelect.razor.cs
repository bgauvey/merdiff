using MerDiff.Sources;
using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Compare;

/// <summary>
/// Shows which Mermaid block of a document is being compared. Documents with several blocks get a
/// dropdown; a single block is shown as text; a document with none gets a message.
/// </summary>
public partial class BlockSelect
{
    /// <summary>The side this is for, such as "Old" or "New".</summary>
    [Parameter, EditorRequired]
    public string Label { get; set; } = "";

    /// <summary>The document, or null to show nothing.</summary>
    [Parameter]
    public DiagramDocument? Document { get; set; }

    /// <summary>The 0-based index of the chosen block, or null when none is chosen.</summary>
    [Parameter]
    public int? SelectedIndex { get; set; }

    /// <summary>Raised when the user chooses a different block.</summary>
    [Parameter]
    public EventCallback<int?> SelectedIndexChanged { get; set; }

    private Task OnChangedAsync(ChangeEventArgs e) =>
        SelectedIndexChanged.InvokeAsync(int.TryParse(e.Value?.ToString(), out var i) ? i : null);
}
