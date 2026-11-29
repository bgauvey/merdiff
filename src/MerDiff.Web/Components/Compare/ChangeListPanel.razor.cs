using MerDiff.Core.Diffing;
using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Compare;

/// <summary>
/// Lists every change grouped by kind (added, removed, modified, renamed, styling) with counts,
/// plus diagram-level changes. Clicking a change raises <see cref="OnSelect"/> so the diagrams can
/// jump to it.
/// </summary>
public partial class ChangeListPanel
{
    private static readonly ChangeKind[] GroupOrder =
        [ChangeKind.Added, ChangeKind.Removed, ChangeKind.Modified, ChangeKind.Renamed, ChangeKind.StyleChanged];

    private List<(ChangeKind Kind, List<ElementDiff> Items)> _groups = [];
    private int _total;

    /// <summary>The diff to list.</summary>
    [Parameter, EditorRequired]
    public required DiagramDiff Diff { get; set; }

    /// <summary>Raised when the user clicks a change.</summary>
    [Parameter]
    public EventCallback<ElementDiff> OnSelect { get; set; }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        _groups = GroupOrder
            .Select(kind => (kind, Diff.Changes.Where(e => e.Change == kind).ToList()))
            .Where(g => g.Item2.Count > 0)
            .ToList();
        _total = Diff.Changes.Count() + Diff.DiagramChanges.Count;
    }

    private static string Title(ChangeKind kind) => kind switch
    {
        ChangeKind.Added => "Added",
        ChangeKind.Removed => "Removed",
        ChangeKind.Modified => "Modified",
        ChangeKind.Renamed => "Renamed",
        ChangeKind.StyleChanged => "Styling only",
        _ => "Unchanged",
    };

    private static string Badge(ChangeKind kind) => kind switch
    {
        ChangeKind.Added => "+",
        ChangeKind.Removed => "−",
        ChangeKind.Modified => "~",
        ChangeKind.Renamed => "→",
        _ => "◇",
    };

    private static string CssFor(ChangeKind kind) => kind.ToString().ToLowerInvariant();

    private static string DescribeId(ElementDiff e) =>
        e.OldId is not null && e.NewId is not null && e.OldId != e.NewId ? $"{e.OldId} → {e.NewId}" : e.Id;

    private static string DescribeProperty(string property) => property switch
    {
        "line" => "line style",
        "arrow" => "arrow heads",
        "linkStyle:default" => "default link style",
        _ when property.StartsWith("classDef:", StringComparison.Ordinal) => $"classDef {property["classDef:".Length..]}",
        _ => property,
    };

    private static string Show(string? value) => string.IsNullOrEmpty(value) ? "(none)" : value;
}
