using MerDiff.Core.Diffing;

namespace MerDiff.Core.Flowchart;

/// <summary>Compares two parsed flowcharts semantically. Line order and whitespace never matter.</summary>
public static class FlowchartDiffer
{
    private const string Unmatched = "\0";

    /// <summary>Compares two flowcharts.</summary>
    /// <param name="oldDiagram">The old version.</param>
    /// <param name="newDiagram">The new version.</param>
    /// <returns>
    /// A diff listing every subgraph, node and edge from both versions (unchanged ones included),
    /// plus diagram-level changes such as direction and <c>classDef</c> definitions.
    /// </returns>
    public static DiagramDiff Compare(FlowchartDiagram oldDiagram, FlowchartDiagram newDiagram)
    {
        var subgraphs = IdentityMatcher.Match(
            oldDiagram.Subgraphs.Keys, newDiagram.Subgraphs.Keys,
            id => oldDiagram.Subgraphs[id].Title, id => newDiagram.Subgraphs[id].Title);
        var nodes = IdentityMatcher.Match(
            oldDiagram.Nodes.Keys, newDiagram.Nodes.Keys,
            id => oldDiagram.Nodes[id].Label, id => newDiagram.Nodes[id].Label);

        // Translate an old-version ID into the new version's ID space; unmatched IDs never collide.
        string? MapSubgraph(string? oldId) =>
            oldId is null ? null : subgraphs.OldToNew.TryGetValue(oldId, out var n) ? n : Unmatched + oldId;

        string MapEndpoint(string oldId) =>
            nodes.OldToNew.TryGetValue(oldId, out var n) ? n
            : subgraphs.OldToNew.TryGetValue(oldId, out var s) ? s
            : Unmatched + oldId;

        var elements = new List<ElementDiff>();
        elements.AddRange(CompareSubgraphs(oldDiagram, newDiagram, subgraphs, MapSubgraph));
        elements.AddRange(CompareNodes(oldDiagram, newDiagram, nodes, MapSubgraph));
        elements.AddRange(CompareEdges(oldDiagram, newDiagram, MapEndpoint));

        return new DiagramDiff(DiagramType.Flowchart, elements, CompareDiagram(oldDiagram, newDiagram));
    }

    private static IEnumerable<ElementDiff> CompareSubgraphs(
        FlowchartDiagram oldD, FlowchartDiagram newD, IdentityMatch match, Func<string?, string?> mapSubgraph)
    {
        foreach (var n in newD.Subgraphs.Values.OrderBy(s => s.Line))
        {
            if (!match.NewToOld.TryGetValue(n.Id, out var oldId))
            {
                yield return new ElementDiff(ElementKind.Subgraph, null, n.Id, ChangeKind.Added, []);
                continue;
            }

            var o = oldD.Subgraphs[oldId];
            var props = new List<PropertyChange>();
            AddIfDifferent(props, "title", o.Title, n.Title, styling: false);
            if (mapSubgraph(o.ParentId) != n.ParentId)
            {
                props.Add(new PropertyChange("parent", o.ParentId, n.ParentId, IsStyling: false));
            }

            AddIfDifferent(props, "direction", o.Direction ?? "", n.Direction ?? "", styling: false);
            AddIfDifferent(props, "classes", string.Join(",", o.Classes), string.Join(",", n.Classes), styling: true);
            AddIfDifferent(props, "style", o.Style, n.Style, styling: true);
            yield return Classify(ElementKind.Subgraph, oldId, n.Id, props, match.RenamedOldIds.Contains(oldId));
        }

        foreach (var o in oldD.Subgraphs.Values.OrderBy(s => s.Line))
        {
            if (!match.OldToNew.ContainsKey(o.Id))
            {
                yield return new ElementDiff(ElementKind.Subgraph, o.Id, null, ChangeKind.Removed, []);
            }
        }
    }

    private static IEnumerable<ElementDiff> CompareNodes(
        FlowchartDiagram oldD, FlowchartDiagram newD, IdentityMatch match, Func<string?, string?> mapSubgraph)
    {
        foreach (var n in newD.Nodes.Values.OrderBy(x => x.Line).ThenBy(x => x.Id, StringComparer.Ordinal))
        {
            if (!match.NewToOld.TryGetValue(n.Id, out var oldId))
            {
                yield return new ElementDiff(ElementKind.Node, null, n.Id, ChangeKind.Added, []);
                continue;
            }

            var o = oldD.Nodes[oldId];
            var props = new List<PropertyChange>();
            AddIfDifferent(props, "label", o.Label, n.Label, styling: false);
            AddIfDifferent(props, "shape", o.Shape.ToString(), n.Shape.ToString(), styling: false);
            if (mapSubgraph(o.SubgraphId) != n.SubgraphId)
            {
                props.Add(new PropertyChange("subgraph", o.SubgraphId, n.SubgraphId, IsStyling: false));
            }

            AddIfDifferent(props, "classes", string.Join(",", o.Classes), string.Join(",", n.Classes), styling: true);
            AddIfDifferent(props, "style", o.Style, n.Style, styling: true);
            AddIfDifferent(props, "click", o.Click, n.Click, styling: true);
            yield return Classify(ElementKind.Node, oldId, n.Id, props, match.RenamedOldIds.Contains(oldId));
        }

        foreach (var o in oldD.Nodes.Values.OrderBy(x => x.Line).ThenBy(x => x.Id, StringComparer.Ordinal))
        {
            if (!match.OldToNew.ContainsKey(o.Id))
            {
                yield return new ElementDiff(ElementKind.Node, o.Id, null, ChangeKind.Removed, []);
            }
        }
    }

    private static List<ElementDiff> CompareEdges(
        FlowchartDiagram oldD, FlowchartDiagram newD, Func<string, string> mapEndpoint)
    {
        var oldKeys = EdgeKeys(oldD.Edges);
        var newKeys = EdgeKeys(newD.Edges);

        var newGroups = newD.Edges
            .GroupBy(e => (e.Source, e.Target))
            .ToDictionary(g => g.Key, g => g.ToList());

        var pairs = new Dictionary<FlowEdge, FlowEdge>(); // new -> old
        var removed = new List<FlowEdge>();

        foreach (var oldGroup in oldD.Edges.GroupBy(e => (Source: mapEndpoint(e.Source), Target: mapEndpoint(e.Target))))
        {
            if (!newGroups.TryGetValue(oldGroup.Key, out var candidates))
            {
                removed.AddRange(oldGroup);
                continue;
            }

            // Duplicate edges between the same pair: pair identical ones first, then the rest in order.
            var remainingOld = oldGroup.ToList();
            var remainingNew = candidates.ToList();
            foreach (var o in remainingOld.ToList())
            {
                var same = remainingNew.FirstOrDefault(n => SameEdge(o, n));
                if (same is not null)
                {
                    pairs[same] = o;
                    remainingOld.Remove(o);
                    remainingNew.Remove(same);
                }
            }

            var paired = Math.Min(remainingOld.Count, remainingNew.Count);
            for (var i = 0; i < paired; i++)
            {
                pairs[remainingNew[i]] = remainingOld[i];
            }

            removed.AddRange(remainingOld.Skip(paired));
        }

        var result = new List<ElementDiff>();
        foreach (var n in newD.Edges)
        {
            if (!pairs.TryGetValue(n, out var o))
            {
                result.Add(new ElementDiff(ElementKind.Edge, null, newKeys[n], ChangeKind.Added, [], NewIndex: n.Index));
                continue;
            }

            var props = new List<PropertyChange>();
            AddIfDifferent(props, "label", o.Label, n.Label, styling: false);
            AddIfDifferent(props, "line", o.Line.ToString(), n.Line.ToString(), styling: false);
            AddIfDifferent(props, "arrow", ArrowText(o), ArrowText(n), styling: false);
            AddIfDifferent(props, "style", o.Style, n.Style, styling: true);
            result.Add(Classify(ElementKind.Edge, oldKeys[o], newKeys[n], props, renamed: false) with
            {
                OldIndex = o.Index,
                NewIndex = n.Index,
            });
        }

        result.AddRange(removed
            .OrderBy(e => e.Index)
            .Select(o => new ElementDiff(ElementKind.Edge, oldKeys[o], null, ChangeKind.Removed, [], OldIndex: o.Index)));
        return result;
    }

    private static List<PropertyChange> CompareDiagram(FlowchartDiagram oldD, FlowchartDiagram newD)
    {
        var props = new List<PropertyChange>();
        AddIfDifferent(props, "direction", oldD.Direction, newD.Direction, styling: false);

        foreach (var name in oldD.ClassDefs.Keys.Union(newD.ClassDefs.Keys).Order(StringComparer.Ordinal))
        {
            var o = oldD.ClassDefs.GetValueOrDefault(name);
            var n = newD.ClassDefs.GetValueOrDefault(name);
            if (o != n)
            {
                props.Add(new PropertyChange($"classDef:{name}", o, n, IsStyling: true));
            }
        }

        AddIfDifferent(props, "linkStyle:default", oldD.DefaultLinkStyle, newD.DefaultLinkStyle, styling: true);
        AddIfDifferent(props, "accTitle", oldD.AccTitle, newD.AccTitle, styling: false);
        AddIfDifferent(props, "accDescr", oldD.AccDescr, newD.AccDescr, styling: false);
        return props;
    }

    /// <summary>Stable display keys: <c>A-&gt;B</c>, then <c>A-&gt;B#1</c>, <c>A-&gt;B#2</c> for duplicates.</summary>
    private static Dictionary<FlowEdge, string> EdgeKeys(IEnumerable<FlowEdge> edges)
    {
        var seen = new Dictionary<(string, string), int>();
        var keys = new Dictionary<FlowEdge, string>();
        foreach (var e in edges)
        {
            var ordinal = seen.GetValueOrDefault((e.Source, e.Target));
            seen[(e.Source, e.Target)] = ordinal + 1;
            keys[e] = ordinal == 0 ? $"{e.Source}->{e.Target}" : $"{e.Source}->{e.Target}#{ordinal}";
        }

        return keys;
    }

    private static bool SameEdge(FlowEdge a, FlowEdge b) =>
        a.Label == b.Label && a.Line == b.Line && a.StartHead == b.StartHead && a.EndHead == b.EndHead && a.Style == b.Style;

    private static string ArrowText(FlowEdge e) => $"{e.StartHead}-{e.EndHead}";

    private static void AddIfDifferent(List<PropertyChange> props, string name, string oldValue, string newValue, bool styling)
    {
        if (!string.Equals(oldValue, newValue, StringComparison.Ordinal))
        {
            props.Add(new PropertyChange(name, oldValue, newValue, styling));
        }
    }

    private static ElementDiff Classify(ElementKind kind, string oldId, string newId, List<PropertyChange> props, bool renamed)
    {
        var change = renamed ? ChangeKind.Renamed
            : props.Any(p => !p.IsStyling) ? ChangeKind.Modified
            : props.Count > 0 ? ChangeKind.StyleChanged
            : ChangeKind.Unchanged;
        return new ElementDiff(kind, oldId, newId, change, props);
    }
}
