using System.Text.RegularExpressions;
using MerDiff.Core;
using MerDiff.Core.Diffing;
using MerDiff.Core.Reporting;
using MerDiff.Web.Services;
using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Compare;

/// <summary>
/// Shows a comparison result. A semantic diff gets the highlighted diagrams (side by side or
/// overlay) with the change list beside them, and SVG, PNG and Markdown export; a fallback gets a
/// banner, both diagrams drawn as they are, and a text diff.
/// </summary>
public partial class CompareResultView
{
    private DiffViewer? _view;
    private bool _exporting;
    private string? _exportError;

    /// <summary>The interop service that downloads exports.</summary>
    [Inject]
    public required MermaidInterop Interop { get; set; }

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

    private Task FocusAsync(ElementDiff element) => _view?.FocusAsync(element) ?? Task.CompletedTask;

    private async Task ExportImageAsync(string format)
    {
        if (_view is null)
        {
            return;
        }

        _exporting = true;
        _exportError = null;
        try
        {
            _exportError = await _view.ExportImageAsync(format, FileName(format), $"{OldSource}  →  {NewSource}");
        }
        finally
        {
            _exporting = false;
        }
    }

    private async Task ExportMarkdownAsync(DiffOutcome.Compared compared)
    {
        _exportError = null;
        var markdown = MarkdownReport.Build(compared, OldSource, NewSource, DateTimeOffset.Now);
        await Interop.DownloadTextAsync(FileName("md"), markdown, "text/markdown");
    }

    /// <summary>A download name such as <c>merdiff-checkout-20261129-1030.svg</c>, based on the new file's name.</summary>
    private string FileName(string extension)
    {
        var path = NewSource.Split(' ', 2)[0];
        var name = Regex.Replace(Path.GetFileNameWithoutExtension(path), "[^A-Za-z0-9._-]+", "-").Trim('-');
        return $"merdiff-{(name.Length > 0 ? name : "diagram")}-{DateTime.Now:yyyyMMdd-HHmm}.{extension}";
    }
}
