using MerDiff.Web.Services;
using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Layout;

/// <summary>
/// A classic Windows status bar: the comparison's summary (or "Ready") on the left, and fixed panes
/// stating that MerDiff only reads and runs on this computer.
/// </summary>
public sealed partial class StatusBar : IDisposable
{
    /// <summary>Supplies the summary of the comparison on screen.</summary>
    [Inject]
    public required DiffCommands Commands { get; set; }

    /// <inheritdoc />
    public void Dispose() => Commands.Changed -= OnChanged;

    /// <inheritdoc />
    protected override void OnInitialized() => Commands.Changed += OnChanged;

    private void OnChanged() => InvokeAsync(StateHasChanged);
}
