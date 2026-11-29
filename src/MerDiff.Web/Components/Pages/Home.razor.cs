using MerDiff.Core;
using MerDiff.Sources;

namespace MerDiff.Web.Components.Pages;

/// <summary>
/// The File System compare page: the user picks an old and a new file (and, for Markdown, a block
/// on each side), and the page compares the selected diagrams.
/// </summary>
public partial class Home
{
    private DiagramDocument? _oldDocument;
    private DiagramDocument? _newDocument;
    private int? _oldIndex;
    private int? _newIndex;
    private DiffOutcome? _outcome;
    private string? _oldText;
    private string? _newText;

    private void OnOldDocumentChanged(DiagramDocument? document)
    {
        _oldDocument = document;
        _oldIndex = document?.Blocks.Count > 0 ? 0 : null;
        RepairNewSide();
        Compare();
    }

    private void OnNewDocumentChanged(DiagramDocument? document)
    {
        _newDocument = document;
        _newIndex = document is null ? null
            : _oldIndex is { } i ? BlockPairing.PartnerOf(i, document)
            : document.Blocks.Count > 0 ? 0 : null;
        Compare();
    }

    /// <summary>Choosing a block on the old side moves the new side to the block at the same position.</summary>
    private void OnOldIndexChanged(int? index)
    {
        _oldIndex = index;
        RepairNewSide();
        Compare();
    }

    /// <summary>Choosing a block on the new side overrides the default pairing without moving the old side.</summary>
    private void OnNewIndexChanged(int? index)
    {
        _newIndex = index;
        Compare();
    }

    private void RepairNewSide()
    {
        if (_newDocument is not null && _oldIndex is { } i)
        {
            _newIndex = BlockPairing.PartnerOf(i, _newDocument);
        }
    }

    private void Compare()
    {
        var oldBlock = Selected(_oldDocument, _oldIndex);
        var newBlock = Selected(_newDocument, _newIndex);
        _oldText = oldBlock?.Text;
        _newText = newBlock?.Text;
        _outcome = oldBlock is null || newBlock is null ? null : DiffEngine.Compare(oldBlock.Text, newBlock.Text);
    }

    private static MermaidBlock? Selected(DiagramDocument? document, int? index) =>
        document is not null && index is { } i && i >= 0 && i < document.Blocks.Count ? document.Blocks[i] : null;
}
