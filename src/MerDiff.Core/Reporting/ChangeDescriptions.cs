using MerDiff.Core.Diffing;

namespace MerDiff.Core.Reporting;

/// <summary>
/// Human-readable wording for changes, shared by the change list and exported reports so both say
/// the same thing.
/// </summary>
public static class ChangeDescriptions
{
    /// <summary>The order change groups are listed in.</summary>
    public static IReadOnlyList<ChangeKind> GroupOrder { get; } =
        [ChangeKind.Added, ChangeKind.Removed, ChangeKind.Modified, ChangeKind.Renamed, ChangeKind.StyleChanged];

    /// <summary>A group heading, such as "Added" or "Styling only".</summary>
    /// <param name="kind">The change kind.</param>
    /// <returns>The heading.</returns>
    public static string Title(ChangeKind kind) => kind switch
    {
        ChangeKind.Added => "Added",
        ChangeKind.Removed => "Removed",
        ChangeKind.Modified => "Modified",
        ChangeKind.Renamed => "Renamed",
        ChangeKind.StyleChanged => "Styling only",
        _ => "Unchanged",
    };

    /// <summary>The badge drawn on changed elements: <c>+ − ~ →</c>, or <c>◇</c> for styling.</summary>
    /// <param name="kind">The change kind.</param>
    /// <returns>The badge symbol.</returns>
    public static string Badge(ChangeKind kind) => kind switch
    {
        ChangeKind.Added => "+",
        ChangeKind.Removed => "−",
        ChangeKind.Modified => "~",
        ChangeKind.Renamed => "→",
        _ => "◇",
    };

    /// <summary>The element kind in lower case, such as <c>node</c> or <c>message</c>.</summary>
    /// <param name="kind">The element kind.</param>
    /// <returns>The name.</returns>
    public static string ElementName(ElementKind kind) => kind.ToString().ToLowerInvariant();

    /// <summary>The element's ID, or <c>old → new</c> when it changed.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The description.</returns>
    public static string Id(ElementDiff element) =>
        element.OldId is not null && element.NewId is not null && element.OldId != element.NewId
            ? $"{element.OldId} → {element.NewId}"
            : element.Id;

    /// <summary>A readable property name, such as "line style" for <c>line</c> or "classDef hot" for <c>classDef:hot</c>.</summary>
    /// <param name="property">The property name from a <see cref="PropertyChange"/>.</param>
    /// <returns>The readable name.</returns>
    public static string Property(string property) => property switch
    {
        "line" => "line style",
        "arrow" => "arrow heads",
        "linkStyle:default" => "default link style",
        _ when property.StartsWith("classDef:", StringComparison.Ordinal) => $"classDef {property["classDef:".Length..]}",
        _ => property,
    };

    /// <summary>A property value for display, or "(none)" when empty.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The display text.</returns>
    public static string Value(string? value) => string.IsNullOrEmpty(value) ? "(none)" : value;

    /// <summary>A one-line summary such as "9 changes: 3 added, 2 removed, 3 modified, 1 renamed".</summary>
    /// <param name="diff">The diff.</param>
    /// <returns>The summary.</returns>
    public static string Summary(DiagramDiff diff)
    {
        if (!diff.HasDifferences)
        {
            return "No differences";
        }

        var total = diff.Changes.Count() + diff.DiagramChanges.Count;
        var parts = GroupOrder
            .Select(k => (Kind: k, Count: diff.Changes.Count(e => e.Change == k)))
            .Where(x => x.Count > 0)
            .Select(x => $"{x.Count} {Title(x.Kind).ToLowerInvariant()}")
            .ToList();
        if (diff.DiagramChanges.Count > 0)
        {
            parts.Add($"{diff.DiagramChanges.Count} to the whole diagram");
        }

        return $"{total} change{(total == 1 ? "" : "s")}: {string.Join(", ", parts)}";
    }
}
