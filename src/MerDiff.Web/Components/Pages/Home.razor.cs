using MerDiff.Sources;

namespace MerDiff.Web.Components.Pages;

/// <summary>The File System compare page: the user picks an old and a new file, and the page compares them.</summary>
public partial class Home
{
    private DiagramDocument? _oldDocument;
    private DiagramDocument? _newDocument;
}
