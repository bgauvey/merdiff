using System.Text.RegularExpressions;
using MerDiff.Core;
using MerDiff.Core.Diffing;
using MerDiff.Core.Reporting;
using MerDiff.Web.Services;
using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Compare;

/// <summary>
/// Shows a comparison result: the highlighted diagrams (side by side or overlay) with the change
/// list beside them, or, for a fallback, a banner, both diagrams drawn as they are, and a text diff.
/// Registers itself with <see cref="DiffCommands"/> so the app toolbar's view, zoom and export
/// commands act on it.
/// </summary>
public sealed partial class CompareResultView : IDiffCommandTarget, IDisposable
{
    private DiffViewer? _view;
    private string? _exportError;
    private DiffOutcome? _announced;

    /// <summary>The interop service that downloads exports.</summary>
    [Inject]
    public required MermaidInterop Interop { get; set; }

    /// <summary>The toolbar connection.</summary>
    [Inject]
    public required DiffCommands Commands { get; set; }

    /// <summary>The comparison result.</summary>
    [Parameter, EditorRequired]
    public required DiffOutcome Outcome { get; set; }

    /// <summary>The old diagram's original text, drawn and text-diffed in a fallback.</summary>
    [Parameter, EditorRequired]
    public string OldText { get; set; } = "";

    /// <summary>The new diagram's original text, drawn and text-diffed in a fallback.</summary>
    [Parameter, EditorRequired]
    public string NewText { get; set; } = "";

    /// <summary>What the old version is, for export titles and reports, such as <c>docs/flow.mmd at main (a1b2c3d)</c>.</summary>
    [Parameter]
    public string OldSource { get; set; } = "old version";

    /// <summary>What the new version is, for export titles and reports.</summary>
    [Parameter]
    public string NewSource { get; set; } = "new version";

    /// <inheritdoc />
    public bool CanOverlay => Outcome is DiffOutcome.Compared { Overlay: not null };

    /// <inheritdoc />
    public bool IsOverlay => _view?.IsOverlay ?? false;

    /// <inheritdoc />
    public bool IsSynced => _view?.IsSynced ?? true;

    /// <inheritdoc />
    public bool HasLegend => Outcome is DiffOutcome.Compared;

    /// <inheritdoc />
    public bool IsLegendVisible => _view?.IsLegendVisible ?? false;

    /// <inheritdoc />
    public bool CanExport => Outcome is DiffOutcome.Compared;

    /// <inheritdoc />
    public string? StatusText => Outcome switch
    {
        DiffOutcome.Compared compared => ChangeDescriptions.Summary(compared.Diff),
        DiffOutcome.Fallback => "Changes can't be highlighted",
        _ => null,
    };

    /// <inheritdoc />
    public Task SetOverlayAsync(bool overlay)
    {
        _view?.SetOverlay(overlay);
        Commands.NotifyChanged();
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task ZoomAsync(double factor) => _view?.ZoomAsync(factor) ?? Task.CompletedTask;

    /// <inheritdoc />
    public Task FitAsync() => _view?.FitAsync() ?? Task.CompletedTask;

    /// <inheritdoc />
    public async Task SetSyncedAsync(bool synced)
    {
        if (_view is not null)
        {
            await _view.SetSyncedAsync(synced);
        }

        Commands.NotifyChanged();
    }

    /// <inheritdoc />
    public void SetLegendVisible(bool visible)
    {
        _view?.SetLegendVisible(visible);
        Commands.NotifyChanged();
    }

    /// <inheritdoc />
    public async Task ExportAsync(string format)
    {
        if (Outcome is not DiffOutcome.Compared compared || _view is null)
        {
            return;
        }

        _exportError = format == "md"
            ? await ExportMarkdownAsync(compared)
            : await _view.ExportImageAsync(format, FileName(format), $"{OldSource}  →  {NewSource}");
        StateHasChanged();
    }

    /// <inheritdoc />
    public void Dispose() => Commands.Detach(this);

    /// <inheritdoc />
    protected override void OnParametersSet() => _exportError = null;

    /// <inheritdoc />
    protected override void OnAfterRender(bool firstRender)
    {
        // Attach after rendering so the toolbar sees the viewer; re-announce when the result changes
        // so the toolbar's enabled states and the status bar update.
        if (!ReferenceEquals(Commands.Target, this) || !ReferenceEquals(_announced, Outcome))
        {
            _announced = Outcome;
            Commands.Attach(this);
        }
    }

    private Task FocusAsync(ElementDiff element) => _view?.FocusAsync(element) ?? Task.CompletedTask;

    private async Task<string?> ExportMarkdownAsync(DiffOutcome.Compared compared)
    {
        var markdown = MarkdownReport.Build(compared, OldSource, NewSource, DateTimeOffset.Now);
        await Interop.DownloadTextAsync(FileName("md"), markdown, "text/markdown");
        return null;
    }

    /// <summary>A download name such as <c>merdiff-checkout-20261129-1030.svg</c>, based on the new file's name.</summary>
    private string FileName(string extension)
    {
        var path = NewSource.Split(' ', 2)[0];
        var name = Regex.Replace(Path.GetFileNameWithoutExtension(path), "[^A-Za-z0-9._-]+", "-").Trim('-');
        return $"merdiff-{(name.Length > 0 ? name : "diagram")}-{DateTime.Now:yyyyMMdd-HHmm}.{extension}";
    }
}
