using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Repository;

/// <summary>A filterable list of a repository's diagram files.</summary>
public partial class DiagramFileList
{
    private string? _filter;

    /// <summary>Repository-relative file paths.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<string> Files { get; set; } = [];

    /// <summary>The chosen file, or null.</summary>
    [Parameter]
    public string? Selected { get; set; }

    /// <summary>Raised when the user chooses a file.</summary>
    [Parameter]
    public EventCallback<string> OnSelect { get; set; }

    private IEnumerable<string> Visible() =>
        string.IsNullOrWhiteSpace(_filter)
            ? Files
            : Files.Where(f => f.Contains(_filter.Trim(), StringComparison.OrdinalIgnoreCase));
}
