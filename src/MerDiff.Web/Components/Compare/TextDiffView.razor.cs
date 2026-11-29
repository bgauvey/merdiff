using MerDiff.Core.Text;
using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Compare;

/// <summary>A plain line-by-line diff of two texts, shown when the diagrams can't be compared semantically.</summary>
public partial class TextDiffView
{
    private IReadOnlyList<LineDiffEntry> _lines = [];

    /// <summary>The old text.</summary>
    [Parameter, EditorRequired]
    public string OldText { get; set; } = "";

    /// <summary>The new text.</summary>
    [Parameter, EditorRequired]
    public string NewText { get; set; } = "";

    /// <inheritdoc />
    protected override void OnParametersSet() => _lines = LineDiff.Compute(OldText, NewText);

    private static string Mark(LineDiffKind kind) => kind switch
    {
        LineDiffKind.Added => "+",
        LineDiffKind.Removed => "−",
        _ => "",
    };
}
