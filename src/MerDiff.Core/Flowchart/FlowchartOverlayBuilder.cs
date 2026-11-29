using System.Text;
using System.Text.RegularExpressions;
using MerDiff.Core.Diffing;

namespace MerDiff.Core.Flowchart;

/// <summary>
/// Builds the overlay diagram: the new version's Mermaid text, plus the removed nodes, subgraphs and
/// edges as faded, dashed ghosts, then the new side's highlights. Mermaid lays out the result fresh.
/// </summary>
/// <remarks>
/// <para>
/// Ghosts get IDs prefixed with <see cref="GhostPrefix"/> so they can't collide with the new
/// version's IDs. A removed node whose subgraph still exists is declared just before that
/// subgraph's <c>end</c>, so it is drawn inside it; otherwise it goes inside its ghost subgraph or at
/// the top level.
/// </para>
/// <para>
/// Only node declarations are inserted into the original text; ghost edges are appended after every
/// original edge, so the declaration indexes that <c>linkStyle</c> uses stay the same.
/// </para>
/// </remarks>
public static partial class FlowchartOverlayBuilder
{
    /// <summary>The prefix for ghost node and subgraph IDs.</summary>
    public const string GhostPrefix = "merdiffOld_";

    /// <summary>CSS class for ghosts of removed elements.</summary>
    public const string GhostClass = "merdiffGhost";

    private const string GhostEdgeStyle = "stroke:#b91c1c,stroke-width:2px,stroke-dasharray:6 4,opacity:0.6";

    [GeneratedRegex(@"[^\p{L}\p{N}_]")]
    private static partial Regex NonIdCharacter();

    /// <summary>Builds the overlay.</summary>
    /// <param name="newSource">The new version's Mermaid text.</param>
    /// <param name="oldDiagram">The parsed old version.</param>
    /// <param name="newDiagram">The parsed new version.</param>
    /// <param name="diff">The diff of the two versions.</param>
    /// <returns>The overlay text and where each removed element is drawn in it.</returns>
    public static OverlayDiagram Build(string newSource, FlowchartDiagram oldDiagram, FlowchartDiagram newDiagram, DiagramDiff diff)
    {
        var taken = new HashSet<string>(newDiagram.Nodes.Keys.Concat(newDiagram.Subgraphs.Keys), StringComparer.Ordinal);
        var ghostIds = new Dictionary<string, string>(StringComparer.Ordinal);
        string GhostId(string oldId)
        {
            if (!ghostIds.TryGetValue(oldId, out var id))
            {
                id = GhostPrefix + NonIdCharacter().Replace(oldId, "_");
                while (!taken.Add(id))
                {
                    id += "_";
                }

                ghostIds[oldId] = id;
            }

            return id;
        }

        var removed = diff.Changes.Where(e => e.Change == ChangeKind.Removed && e.OldId is not null).ToList();
        var removedNodes = removed.Where(e => e.Kind == ElementKind.Node).Select(e => oldDiagram.Nodes[e.OldId!]).ToList();
        var removedSubgraphs = removed.Where(e => e.Kind == ElementKind.Subgraph)
            .Select(e => oldDiagram.Subgraphs[e.OldId!]).ToDictionary(s => s.Id, StringComparer.Ordinal);

        // Old ID to new ID for everything that survived, so ghosts can attach to what is still there.
        var survivors = diff.Elements
            .Where(e => e.Kind != ElementKind.Edge && e.OldId is not null && e.NewId is not null)
            .ToDictionary(e => e.OldId!, e => e.NewId!, StringComparer.Ordinal);

        foreach (var node in removedNodes)
        {
            GhostId(node.Id);
        }

        foreach (var id in removedSubgraphs.Keys)
        {
            GhostId(id);
        }

        // Ghost nodes and subgraphs, grouped by where they're declared.
        var insertBeforeLine = new Dictionary<int, List<string>>();
        var appended = new List<string>();

        void Place(string declaration, string? oldParentId)
        {
            if (oldParentId is not null && survivors.TryGetValue(oldParentId, out var newParent)
                && newDiagram.Subgraphs.TryGetValue(newParent, out var parent) && parent.EndLine > parent.Line)
            {
                if (!insertBeforeLine.TryGetValue(parent.EndLine, out var list))
                {
                    insertBeforeLine[parent.EndLine] = list = [];
                }

                list.Add(declaration);
            }
            else
            {
                appended.Add(declaration);
            }
        }

        string GhostNode(FlowNode node) => FlowchartSyntax.DeclareNode(ghostIds[node.Id], node.Shape, $"− {node.Label}");

        // Removed subgraphs are written as blocks (nesting removed children), placed like nodes.
        string GhostSubgraph(FlowSubgraph sg)
        {
            var sb = new StringBuilder($"subgraph {ghostIds[sg.Id]}[\"− {sg.Title.Replace("\"", "#quot;", StringComparison.Ordinal)}\"]\n");
            foreach (var child in removedSubgraphs.Values.Where(s => s.ParentId == sg.Id).OrderBy(s => s.Line))
            {
                sb.Append(GhostSubgraph(child)).Append('\n');
            }

            foreach (var node in removedNodes.Where(n => n.SubgraphId == sg.Id))
            {
                sb.Append(GhostNode(node)).Append('\n');
            }

            return sb.Append("end").ToString();
        }

        foreach (var sg in removedSubgraphs.Values.Where(s => s.ParentId is null || !removedSubgraphs.ContainsKey(s.ParentId)).OrderBy(s => s.Line))
        {
            Place(GhostSubgraph(sg), sg.ParentId);
        }

        foreach (var node in removedNodes.Where(n => n.SubgraphId is null || !removedSubgraphs.ContainsKey(n.SubgraphId)))
        {
            Place(GhostNode(node), node.SubgraphId);
        }

        // Ghost edges between whatever their endpoints became: a survivor's new ID or a ghost ID.
        string? Endpoint(string oldId) =>
            survivors.TryGetValue(oldId, out var newId) ? newId
            : ghostIds.TryGetValue(oldId, out var ghost) ? ghost
            : null;

        var ghostEdges = new List<string>();
        var ghostEdgeIndexes = new Dictionary<int, int>();
        foreach (var e in removed.Where(e => e.Kind == ElementKind.Edge && e.OldIndex is not null))
        {
            var edge = oldDiagram.Edges[e.OldIndex!.Value];
            if (Endpoint(edge.Source) is { } source && Endpoint(edge.Target) is { } target)
            {
                ghostEdgeIndexes[edge.Index] = newDiagram.Edges.Count + ghostEdges.Count;
                ghostEdges.Add(FlowchartSyntax.EdgeStatement(source, target, edge));
            }
        }

        // Assemble: the new text with insertions, then appended ghosts, then ghost edges.
        var lines = newSource.Replace("\r\n", "\n").TrimEnd().Split('\n');
        var body = new StringBuilder();
        for (var i = 0; i < lines.Length; i++)
        {
            if (insertBeforeLine.TryGetValue(i + 1, out var inserted))
            {
                inserted.ForEach(line => body.Append(line).Append('\n'));
            }

            body.Append(lines[i]).Append('\n');
        }

        if (appended.Count + ghostEdges.Count > 0)
        {
            body.Append("%% MerDiff: removed elements\n");
            appended.ForEach(line => body.Append(line).Append('\n'));
            ghostEdges.ForEach(line => body.Append(line).Append('\n'));
        }

        // The new side's highlights; they only reference the new version's IDs and edge indexes.
        var sb = new StringBuilder(FlowchartHighlighter.Highlight(body.ToString(), newDiagram, diff, DiffSide.New));
        sb.Append($"classDef {GhostClass} fill:#dc26260f,stroke:#b91c1c,stroke-width:2px,stroke-dasharray:6 4,color:#b91c1c,opacity:0.6\n");
        if (ghostIds.Count > 0)
        {
            sb.Append($"class {string.Join(",", ghostIds.Values)} {GhostClass}\n");
        }

        if (ghostEdgeIndexes.Count > 0)
        {
            sb.Append($"linkStyle {string.Join(",", ghostEdgeIndexes.Values.Order())} {GhostEdgeStyle}\n");
        }

        return new OverlayDiagram(sb.ToString(), ghostIds, ghostEdgeIndexes);
    }
}
