using MerDiff.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace MerDiff.Web.Components.Layout;

/// <summary>
/// The app's single toolbar, styled like a classic Windows application: where to compare from
/// (Files, Repository, Remote), then the view, zoom and export commands, which act on the
/// comparison on screen and are disabled when there is none.
/// </summary>
public sealed partial class AppToolbar : IDisposable
{
    /// <summary>Connects the toolbar to the comparison on screen.</summary>
    [Inject]
    public required DiffCommands Commands { get; set; }

    /// <summary>Used to highlight the current page's button.</summary>
    [Inject]
    public required NavigationManager Navigation { get; set; }

    private IDiffCommandTarget? Target => Commands.Target;

    /// <inheritdoc />
    public void Dispose()
    {
        Commands.Changed -= OnCommandsChanged;
        Navigation.LocationChanged -= OnLocationChanged;
    }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        Commands.Changed += OnCommandsChanged;
        Navigation.LocationChanged += OnLocationChanged;
    }

    private bool IsCurrent(string page)
    {
        var path = Navigation.ToBaseRelativePath(Navigation.Uri).Split('?', '#')[0].TrimEnd('/');
        return string.Equals(path, page, StringComparison.OrdinalIgnoreCase);
    }

    private async Task RunAsync(Func<IDiffCommandTarget, Task> command)
    {
        if (Target is { } target)
        {
            await command(target);
        }
    }

    private void Run(Action<IDiffCommandTarget> command)
    {
        if (Target is { } target)
        {
            command(target);
        }
    }

    private void OnCommandsChanged() => InvokeAsync(StateHasChanged);

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e) => InvokeAsync(StateHasChanged);
}
