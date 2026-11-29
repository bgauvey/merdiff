using MerDiff.Core;
using MerDiff.Core.Diffing;
using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Compare;

/// <summary>
/// Shows a comparison result. A semantic diff gets the highlighted diagrams (side by side or
/// overlay) with the change list beside them; a fallback gets a banner, both diagrams drawn as they
/// are, and a text diff.
/// </summary>
public partial class CompareResultView
{
    private DiffViewer? _view;

    /// <summary>The comparison result.</summary>
    [Parameter, EditorRequired]
    public required DiffOutcome Outcome { get; set; }

    /// <summary>The old diagram's original text, drawn and text-diffed in a fallback.</summary>
    [Parameter, EditorRequired]
    public string OldText { get; set; } = "";

    /// <summary>The new diagram's original text, drawn and text-diffed in a fallback.</summary>
    [Parameter, EditorRequired]
    public string NewText { get; set; } = "";

    private Task FocusAsync(ElementDiff element) => _view?.FocusAsync(element) ?? Task.CompletedTask;
}
