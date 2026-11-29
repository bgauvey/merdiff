using MerDiff.Core;
using MerDiff.Core.Diffing;
using Microsoft.AspNetCore.Components;

namespace MerDiff.Web.Components.Compare;

/// <summary>
/// Shows the result of a comparison as text: change counts, diagram-level notes and a table of
/// changed elements, or the reason highlighting isn't possible.
/// </summary>
/// <remarks>A stand-in until the rendered diff view and change-list panel arrive in step 3.</remarks>
public partial class ComparisonSummary
{
    private static readonly ChangeKind[] Order =
        [ChangeKind.Added, ChangeKind.Removed, ChangeKind.Modified, ChangeKind.Renamed, ChangeKind.StyleChanged];

    /// <summary>The comparison result to show.</summary>
    [Parameter, EditorRequired]
    public DiffOutcome? Outcome { get; set; }

    private static IEnumerable<(ChangeKind Kind, int Count)> Counts(DiagramDiff diff) =>
        Order.Select(k => (k, diff.Changes.Count(e => e.Change == k))).Where(x => x.Item2 > 0);

    private static string Describe(ChangeKind kind) => kind switch
    {
        ChangeKind.Added => "added",
        ChangeKind.Removed => "removed",
        ChangeKind.Modified => "modified",
        ChangeKind.Renamed => "renamed",
        ChangeKind.StyleChanged => "styling",
        _ => "unchanged",
    };

    private static string Show(string? value) => string.IsNullOrEmpty(value) ? "(none)" : value;
}
