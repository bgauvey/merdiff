using MerDiff.Core.Diffing;
using MerDiff.Core.Reporting;
using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Compare;

/// <summary>
/// Lists every change grouped by kind (added, removed, modified, renamed, styling) with counts,
/// plus diagram-level changes. Clicking a change raises <see cref="OnSelect"/> so the diagrams can
/// jump to it.
/// </summary>
public partial class ChangeListPanel
{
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
        _groups = ChangeDescriptions.GroupOrder
            .Select(kind => (kind, Diff.Changes.Where(e => e.Change == kind).ToList()))
            .Where(g => g.Item2.Count > 0)
            .ToList();
        _total = Diff.Changes.Count() + Diff.DiagramChanges.Count;
    }

    private static string Title(ChangeKind kind) => ChangeDescriptions.Title(kind);

    private static string Badge(ChangeKind kind) => ChangeDescriptions.Badge(kind);

    private static string CssFor(ChangeKind kind) => kind.ToString().ToLowerInvariant();

    private static string DescribeId(ElementDiff e) => ChangeDescriptions.Id(e);

    private static string DescribeProperty(string property) => ChangeDescriptions.Property(property);

    private static string Show(string? value) => ChangeDescriptions.Value(value);
}
