using MerDiff.Sources.Git;
using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Repository;

/// <summary>Lists the diagram files that differ between two revisions, with how each one changed.</summary>
public partial class ChangedFileList
{
    /// <summary>The changed files.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<DiagramFileChange> Changes { get; set; } = [];

    /// <summary>The chosen file, or null.</summary>
    [Parameter]
    public DiagramFileChange? Selected { get; set; }

    /// <summary>Raised when the user chooses a file.</summary>
    [Parameter]
    public EventCallback<DiagramFileChange> OnSelect { get; set; }
}
