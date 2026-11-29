using MerDiff.Sources;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace MerDiff.Web.Components.Compare;

/// <summary>Lets the user pick or drop one <c>.mmd</c> or <c>.md</c> file and loads it.</summary>
public partial class DiagramFilePicker
{
    private bool _loading;
    private string? _error;

    /// <summary>The side this picker is for, shown as its heading, such as "Old" or "New".</summary>
    [Parameter, EditorRequired]
    public string SideLabel { get; set; } = "";

    /// <summary>The loaded document, or null when no file is chosen.</summary>
    [Parameter]
    public DiagramDocument? Document { get; set; }

    /// <summary>Raised when a file is loaded or removed.</summary>
    [Parameter]
    public EventCallback<DiagramDocument?> DocumentChanged { get; set; }

    private async Task OnFileChangedAsync(InputFileChangeEventArgs e)
    {
        _error = null;
        var file = e.File;
        if (file.Size > DiagramDocumentLoader.DefaultMaxBytes)
        {
            _error = $"'{file.Name}' is larger than the 1 MB limit.";
            return;
        }

        _loading = true;
        try
        {
            await using var stream = file.OpenReadStream(DiagramDocumentLoader.DefaultMaxBytes);
            var document = await DiagramDocumentLoader.LoadAsync(stream, file.Name);
            await DocumentChanged.InvokeAsync(document);
        }
        catch (DocumentLoadException ex)
        {
            _error = ex.Message;
        }
        catch (IOException)
        {
            _error = $"'{file.Name}' couldn't be read. Try choosing it again.";
        }
        finally
        {
            _loading = false;
        }
    }

    private async Task ClearAsync()
    {
        _error = null;
        await DocumentChanged.InvokeAsync(null);
    }
}
