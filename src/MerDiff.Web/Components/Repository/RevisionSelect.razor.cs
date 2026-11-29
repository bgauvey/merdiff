using MerDiff.Sources.Git;
using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Repository;

/// <summary>A dropdown of revisions grouped as working changes, branches, tags and commits.</summary>
public partial class RevisionSelect
{
    private const int MaxSummaryLength = 60;

    /// <summary>The side this is for, such as "Old" or "New".</summary>
    [Parameter, EditorRequired]
    public string Label { get; set; } = "";

    /// <summary>The revisions to offer, in display order.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<Revision> Revisions { get; set; } = [];

    /// <summary>The chosen revision, or null.</summary>
    [Parameter]
    public Revision? Selected { get; set; }

    /// <summary>Raised when the user chooses a revision.</summary>
    [Parameter]
    public EventCallback<Revision?> SelectedChanged { get; set; }

    private string SelectedValue
    {
        get
        {
            var index = Selected is null ? -1 : Revisions.ToList().IndexOf(Selected);
            return index < 0 ? "" : index.ToString();
        }
    }

    private IEnumerable<(string Title, List<(Revision Revision, int Index)> Items)> Groups()
    {
        var indexed = Revisions.Select((r, i) => (r, i)).ToList();
        (string, Func<Revision, bool>)[] groups =
        [
            ("Uncommitted", r => r.Kind is RevisionKind.WorkingCopy or RevisionKind.Staged),
            ("Current", r => r.Kind == RevisionKind.Head),
            ("Branches", r => r.Kind == RevisionKind.Branch),
            ("Tags", r => r.Kind == RevisionKind.Tag),
            ("Commits", r => r.Kind == RevisionKind.Commit),
        ];

        foreach (var (title, match) in groups)
        {
            var items = indexed.Where(x => match(x.r)).ToList();
            if (items.Count > 0)
            {
                yield return (title, items);
            }
        }
    }

    private static string Describe(Revision revision)
    {
        if (revision.Kind != RevisionKind.Commit)
        {
            return revision.DisplayName;
        }

        var summary = revision.Summary ?? "";
        if (summary.Length > MaxSummaryLength)
        {
            summary = summary[..(MaxSummaryLength - 1)] + "…";
        }

        var date = revision.When is { } when ? $" · {when:yyyy-MM-dd}" : "";
        var moved = revision.FilePath is { } path ? $" · as {path}" : "";
        return $"{revision.ShortSha} {summary}{date}{moved}";
    }

    private Task OnChangedAsync(ChangeEventArgs e) =>
        SelectedChanged.InvokeAsync(
            int.TryParse(e.Value?.ToString(), out var i) && i >= 0 && i < Revisions.Count ? Revisions[i] : null);
}
