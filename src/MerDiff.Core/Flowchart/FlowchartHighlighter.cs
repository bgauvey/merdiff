using System.Text;
using System.Text.RegularExpressions;
using MerDiff.Core.Diffing;

namespace MerDiff.Core.Flowchart;

/// <summary>
/// Adds highlight styling to one side's Mermaid source so Mermaid itself draws the diff. The
/// original text is kept unchanged; MerDiff only appends statements after it, so the generated
/// SVG never needs to be edited.
/// </summary>
/// <remarks>
/// Appended statements: one <c>classDef</c> per change kind, <c>class</c> statements for changed
/// nodes and subgraphs, <c>linkStyle</c> statements for changed edges, and a redeclaration of each
/// changed node with a badge in front of its label (<c>+</c> added, <c>−</c> removed, <c>~</c>
/// modified, <c>→</c> renamed), so colour is never the only signal. Edges and subgraphs carry
/// a distinct line pattern for the same reason: removed is dashed, modified dash-dot, styling dotted.
/// </remarks>
public static partial class FlowchartHighlighter
{
    /// <summary>CSS class for added elements.</summary>
    public const string AddedClass = "merdiffAdded";

    /// <summary>CSS class for removed elements.</summary>
    public const string RemovedClass = "merdiffRemoved";

    /// <summary>CSS class for modified elements.</summary>
    public const string ModifiedClass = "merdiffModified";

    /// <summary>CSS class for renamed elements.</summary>
    public const string RenamedClass = "merdiffRenamed";

    /// <summary>CSS class for elements whose only change is styling.</summary>
    public const string StyleChangedClass = "merdiffStyle";

    /// <summary>The comment line that separates the original source from the appended highlights.</summary>
    public const string Marker = "%% MerDiff highlights";

    private static readonly IReadOnlyDictionary<NodeShape, (string Open, string Close)> ShapeSyntax =
        FlowchartSyntax.Shapes
            .SelectMany(s => s.Closes.Select(c => (c.Shape, s.Open, c.Close)))
            .ToDictionary(x => x.Shape, x => (x.Open, x.Close));

    [GeneratedRegex(@"^[\p{L}\p{N}_](?:[\p{L}\p{N}_]|-(?=[\p{L}\p{N}_]))*$")]
    private static partial Regex PlainId();

    /// <summary>Returns <paramref name="source"/> with highlight statements appended for one side.</summary>
    /// <param name="source">That side's original Mermaid text.</param>
    /// <param name="diagram">That side's parsed diagram (used for node labels and shapes).</param>
    /// <param name="diff">The diff of the two versions.</param>
    /// <param name="side">
    /// Which side <paramref name="source"/> is. The old side shows removed, modified, renamed and
    /// styling changes; the new side shows added, modified, renamed and styling changes.
    /// </param>
    /// <returns>Mermaid text ready to render.</returns>
    public static string Highlight(string source, FlowchartDiagram diagram, DiagramDiff diff, DiffSide side)
    {
        var classes = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var links = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        var badges = new List<string>();

        foreach (var e in diff.Changes)
        {
            var id = side == DiffSide.Old ? e.OldId : e.NewId;
            if (id is null)
            {
                continue; // added elements don't exist on the old side, removed ones not on the new side
            }

            var cssClass = ClassFor(e.Change);
            switch (e.Kind)
            {
                case ElementKind.Node when diagram.Nodes.TryGetValue(id, out var node):
                    Add(classes, cssClass, id);
                    if (BadgeFor(e.Change) is { } badge)
                    {
                        badges.Add(Declare(node, $"{badge} {node.Label}"));
                    }

                    break;

                // Subgraph IDs taken from titles can contain spaces, which 'class' can't name.
                case ElementKind.Subgraph when PlainId().IsMatch(id):
                    Add(classes, cssClass, id);
                    break;

                case ElementKind.Edge when (side == DiffSide.Old ? e.OldIndex : e.NewIndex) is { } index:
                    Add(links, cssClass, index);
                    break;
            }
        }

        var sb = new StringBuilder(source.TrimEnd()).Append('\n').Append(Marker).Append('\n');
        sb.Append($"classDef {AddedClass} fill:#16a34a33,stroke:#15803d,stroke-width:3px\n");
        sb.Append($"classDef {RemovedClass} fill:#dc262633,stroke:#b91c1c,stroke-width:3px,stroke-dasharray:6 4\n");
        sb.Append($"classDef {ModifiedClass} fill:#f59e0b33,stroke:#b45309,stroke-width:3px,stroke-dasharray:8 3 2 3\n");
        sb.Append($"classDef {RenamedClass} fill:#2563eb33,stroke:#1d4ed8,stroke-width:3px\n");
        sb.Append($"classDef {StyleChangedClass} stroke:#6b7280,stroke-width:2px,stroke-dasharray:2 3\n");

        foreach (var line in badges)
        {
            sb.Append(line).Append('\n');
        }

        foreach (var (cssClass, ids) in classes)
        {
            sb.Append($"class {string.Join(",", ids)} {cssClass}\n");
        }

        foreach (var (cssClass, indexes) in links)
        {
            sb.Append($"linkStyle {string.Join(",", indexes.Order())} {EdgeStyleFor(cssClass)}\n");
        }

        return sb.ToString();
    }

    private static void Add<T>(Dictionary<string, List<T>> map, string key, T value)
    {
        if (!map.TryGetValue(key, out var list))
        {
            map[key] = list = [];
        }

        list.Add(value);
    }

    /// <summary>Redeclares a node with a new label. A later declaration replaces the label without moving the node.</summary>
    private static string Declare(FlowNode node, string label)
    {
        var (open, close) = ShapeSyntax[node.Shape];
        return $"{node.Id}{open}\"{label.Replace("\"", "#quot;", StringComparison.Ordinal)}\"{close}";
    }

    private static string ClassFor(ChangeKind change) => change switch
    {
        ChangeKind.Added => AddedClass,
        ChangeKind.Removed => RemovedClass,
        ChangeKind.Modified => ModifiedClass,
        ChangeKind.Renamed => RenamedClass,
        ChangeKind.StyleChanged => StyleChangedClass,
        _ => throw new ArgumentOutOfRangeException(nameof(change), change, "Unchanged elements aren't highlighted."),
    };

    private static string? BadgeFor(ChangeKind change) => change switch
    {
        ChangeKind.Added => "+",
        ChangeKind.Removed => "−",
        ChangeKind.Modified => "~",
        ChangeKind.Renamed => "→",
        _ => null,
    };

    private static string EdgeStyleFor(string cssClass) => cssClass switch
    {
        AddedClass => "stroke:#15803d,stroke-width:3px",
        RemovedClass => "stroke:#b91c1c,stroke-width:3px,stroke-dasharray:6 4",
        ModifiedClass => "stroke:#b45309,stroke-width:3px,stroke-dasharray:8 3 2 3",
        _ => "stroke:#6b7280,stroke-width:2px,stroke-dasharray:2 3",
    };
}
