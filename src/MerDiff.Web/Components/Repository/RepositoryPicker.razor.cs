using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Repository;

/// <summary>Asks for a repository folder, with a list of recently opened repositories.</summary>
public partial class RepositoryPicker
{
    private string? _path;

    /// <summary>The path shown when the picker first appears.</summary>
    [Parameter]
    public string? InitialPath { get; set; }

    /// <summary>Recently opened repositories, newest first.</summary>
    [Parameter]
    public IReadOnlyList<string> Recent { get; set; } = [];

    /// <summary>An error from the last attempt to open a repository, or null.</summary>
    [Parameter]
    public string? Error { get; set; }

    /// <summary>True while a repository is being opened.</summary>
    [Parameter]
    public bool Busy { get; set; }

    /// <summary>Raised with the folder path the user wants to open.</summary>
    [Parameter]
    public EventCallback<string> OnOpen { get; set; }

    /// <inheritdoc />
    protected override void OnInitialized() => _path = InitialPath;

    private Task SubmitAsync() => string.IsNullOrWhiteSpace(_path) ? Task.CompletedTask : OpenAsync(_path);

    private Task OpenAsync(string path)
    {
        _path = path;
        return OnOpen.InvokeAsync(path);
    }
}
