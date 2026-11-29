using MerDiff.Core;
using MerDiff.Sources;
using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Compare;

/// <summary>
/// Compares two loaded documents: lets the user pick a Mermaid block on each side (block <em>n</em>
/// pairs with block <em>n</em> by default) and shows the result. Shared by every input mode.
/// </summary>
public partial class DocumentComparison
{
    private DiagramDocument? _shownOld;
    private DiagramDocument? _shownNew;
    private int? _oldIndex;
    private int? _newIndex;
    private DiffOutcome? _outcome;
    private string? _oldText;
    private string? _newText;

    /// <summary>The old document, or null when not chosen yet.</summary>
    [Parameter]
    public DiagramDocument? OldDocument { get; set; }

    /// <summary>The new document, or null when not chosen yet.</summary>
    [Parameter]
    public DiagramDocument? NewDocument { get; set; }

    /// <summary>What the old document is, such as its file name or <c>path at revision</c>; defaults to the file name.</summary>
    [Parameter]
    public string? OldSourceLabel { get; set; }

    /// <summary>What the new document is; defaults to the file name.</summary>
    [Parameter]
    public string? NewSourceLabel { get; set; }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        var oldChanged = !ReferenceEquals(OldDocument, _shownOld);
        var newChanged = !ReferenceEquals(NewDocument, _shownNew);
        if (!oldChanged && !newChanged)
        {
            return;
        }

        _shownOld = OldDocument;
        _shownNew = NewDocument;
        if (oldChanged)
        {
            _oldIndex = OldDocument?.Blocks.Count > 0 ? 0 : null;
        }

        _newIndex = NewDocument is null ? null
            : _oldIndex is { } i ? BlockPairing.PartnerOf(i, NewDocument)
            : NewDocument.Blocks.Count > 0 ? 0 : null;
        Compare();
    }

    /// <summary>Choosing a block on the old side moves the new side to the block at the same position.</summary>
    private void OnOldIndexChanged(int? index)
    {
        _oldIndex = index;
        if (NewDocument is not null && index is { } i)
        {
            _newIndex = BlockPairing.PartnerOf(i, NewDocument);
        }

        Compare();
    }

    /// <summary>Choosing a block on the new side overrides the default pairing without moving the old side.</summary>
    private void OnNewIndexChanged(int? index)
    {
        _newIndex = index;
        Compare();
    }

    private void Compare()
    {
        var oldBlock = Selected(OldDocument, _oldIndex);
        var newBlock = Selected(NewDocument, _newIndex);
        _oldText = oldBlock?.Text;
        _newText = newBlock?.Text;
        _outcome = oldBlock is null || newBlock is null ? null : DiffEngine.Compare(oldBlock.Text, newBlock.Text);
    }

    /// <summary>The source label, plus which block was compared when the file has several.</summary>
    private static string Describe(string? label, DiagramDocument? document, int? index)
    {
        var text = label ?? document?.FileName ?? "";
        return document is { Blocks.Count: > 1 } && index is { } i && i < document.Blocks.Count
            ? $"{text}, diagram {i + 1} ({document.Blocks[i].Label})"
            : text;
    }

    private static MermaidBlock? Selected(DiagramDocument? document, int? index) =>
        document is not null && index is { } i && i >= 0 && i < document.Blocks.Count ? document.Blocks[i] : null;
}
