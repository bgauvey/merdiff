using MerDiff.Core.Diffing;

namespace MerDiff.Core.Sequence;

/// <summary>
/// Compares two parsed sequence diagrams. Participants are matched by ID (their order doesn't count);
/// statements are ordered lists aligned by longest common subsequence, and blocks are compared
/// section by section, recursively.
/// </summary>
/// <remarks>
/// Statements match exactly on: messages (from, to, arrow, text); notes (placement, participants,
/// text); activations (kind, participant); blocks (kind, label). Between two matches, an unmatched
/// old and new statement of the same kind (messages between the same participants, notes over the
/// same participants, blocks of the same kind) are paired as modified rather than shown as a removal
/// plus an addition. A statement that moved is reported as removed and added.
/// </remarks>
public static class SequenceDiffer
{
    private const char Separator = '\u001f';
    private const int MaxIdTextLength = 48;

    /// <summary>Compares two sequence diagrams.</summary>
    /// <param name="oldDiagram">The old version.</param>
    /// <param name="newDiagram">The new version.</param>
    /// <returns>
    /// A diff listing every participant and statement from both versions (unchanged ones included),
    /// plus diagram-level changes such as <c>autonumber</c> and <c>title</c>. Statement elements carry
    /// their <see cref="SequenceItem.RenderIndex"/> in <see cref="ElementDiff.OldIndex"/> and <see cref="ElementDiff.NewIndex"/>.
    /// </returns>
    public static DiagramDiff Compare(SequenceDiagram oldDiagram, SequenceDiagram newDiagram)
    {
        var elements = new List<ElementDiff>();
        CompareParticipants(oldDiagram, newDiagram, elements);
        CompareLists(oldDiagram.Items, newDiagram.Items, elements);

        var diagram = new List<PropertyChange>();
        AddIfDifferent(diagram, "autonumber", oldDiagram.Autonumber is null ? "off" : $"on {oldDiagram.Autonumber}".Trim(),
            newDiagram.Autonumber is null ? "off" : $"on {newDiagram.Autonumber}".Trim(), styling: false);
        AddIfDifferent(diagram, "title", oldDiagram.Title, newDiagram.Title, styling: false);
        AddIfDifferent(diagram, "accTitle", oldDiagram.AccTitle, newDiagram.AccTitle, styling: false);
        AddIfDifferent(diagram, "accDescr", oldDiagram.AccDescr, newDiagram.AccDescr, styling: false);

        return new DiagramDiff(DiagramType.Sequence, elements, diagram);
    }

    private static void CompareParticipants(SequenceDiagram oldD, SequenceDiagram newD, List<ElementDiff> output)
    {
        foreach (var n in newD.Participants.Values.OrderBy(p => p.Line))
        {
            if (!oldD.Participants.TryGetValue(n.Id, out var o))
            {
                output.Add(new ElementDiff(ElementKind.Participant, null, n.Id, ChangeKind.Added, []));
                continue;
            }

            var props = new List<PropertyChange>();
            AddIfDifferent(props, "label", o.Label, n.Label, styling: false);
            AddIfDifferent(props, "kind", o.Kind.ToString(), n.Kind.ToString(), styling: false);
            AddIfDifferent(props, "box", o.Box ?? "", n.Box ?? "", styling: false);
            output.Add(new ElementDiff(ElementKind.Participant, o.Id, n.Id, Classify(props), props));
        }

        foreach (var o in oldD.Participants.Values.OrderBy(p => p.Line).Where(p => !newD.Participants.ContainsKey(p.Id)))
        {
            output.Add(new ElementDiff(ElementKind.Participant, o.Id, null, ChangeKind.Removed, []));
        }
    }

    /// <summary>Aligns two statement lists by LCS on <see cref="Key"/>, pairing leftovers within each gap.</summary>
    private static void CompareLists(IReadOnlyList<SequenceItem> a, IReadOnlyList<SequenceItem> b, List<ElementDiff> output)
    {
        var ka = a.Select(Key).ToArray();
        var kb = b.Select(Key).ToArray();
        int n = a.Count, m = b.Count;
        var lcs = new int[n + 1, m + 1];
        for (var i = n - 1; i >= 0; i--)
        {
            for (var j = m - 1; j >= 0; j--)
            {
                lcs[i, j] = ka[i] == kb[j] ? lcs[i + 1, j + 1] + 1 : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
            }
        }

        var gapOld = new List<SequenceItem>();
        var gapNew = new List<SequenceItem>();
        int x = 0, y = 0;
        while (x < n || y < m)
        {
            if (x < n && y < m && ka[x] == kb[y])
            {
                FlushGap(gapOld, gapNew, output);
                CompareMatched(a[x++], b[y++], output);
            }
            else if (y < m && (x == n || lcs[x, y + 1] >= lcs[x + 1, y]))
            {
                gapNew.Add(b[y++]);
            }
            else
            {
                gapOld.Add(a[x++]);
            }
        }

        FlushGap(gapOld, gapNew, output);
    }

    /// <summary>Pairs same-kind statements in a gap, in order; the rest are removed or added.</summary>
    private static void FlushGap(List<SequenceItem> gapOld, List<SequenceItem> gapNew, List<ElementDiff> output)
    {
        var next = 0;
        foreach (var o in gapOld)
        {
            var match = -1;
            for (var j = next; j < gapNew.Count; j++)
            {
                if (Pairable(o, gapNew[j]))
                {
                    match = j;
                    break;
                }
            }

            if (match < 0)
            {
                AddWhole(o, ChangeKind.Removed, output);
                continue;
            }

            for (var j = next; j < match; j++)
            {
                AddWhole(gapNew[j], ChangeKind.Added, output);
            }

            CompareMatched(o, gapNew[match], output);
            next = match + 1;
        }

        for (var j = next; j < gapNew.Count; j++)
        {
            AddWhole(gapNew[j], ChangeKind.Added, output);
        }

        gapOld.Clear();
        gapNew.Clear();
    }

    private static void CompareMatched(SequenceItem o, SequenceItem n, List<ElementDiff> output)
    {
        var props = new List<PropertyChange>();
        switch (o.Kind)
        {
            case SequenceItemKind.Message:
                AddIfDifferent(props, "text", o.Text, n.Text, styling: false);
                AddIfDifferent(props, "arrow", o.Arrow, n.Arrow, styling: false);
                AddIfDifferent(props, "activation", o.ActivationMarker, n.ActivationMarker, styling: false);
                break;
            case SequenceItemKind.Note:
                AddIfDifferent(props, "text", o.Text, n.Text, styling: false);
                AddIfDifferent(props, "placement", o.Placement, n.Placement, styling: false);
                break;
            case SequenceItemKind.Block:
                // A rect's "label" is its colour, so changing it is styling.
                AddIfDifferent(props, o.BlockKind == "rect" ? "color" : "label", o.Text, n.Text, styling: o.BlockKind == "rect");
                AddIfDifferent(props, "branches", BranchLabels(o), BranchLabels(n), styling: false);
                break;
        }

        output.Add(new ElementDiff(KindOf(o), IdOf(o), IdOf(n), Classify(props), props, o.RenderIndex, n.RenderIndex));

        if (o.Kind != SequenceItemKind.Block)
        {
            return;
        }

        foreach (var (oldIndex, newIndex) in AlignSections(o.Sections, n.Sections))
        {
            CompareLists(
                oldIndex is { } i ? o.Sections[i].Items : [],
                newIndex is { } j ? n.Sections[j].Items : [],
                output);
        }
    }

    /// <summary>The <c>else</c>/<c>and</c>/<c>option</c> labels after the first section, such as <c>timeout | failure</c>.</summary>
    private static string BranchLabels(SequenceItem block) => string.Join(" | ", block.Sections.Skip(1).Select(s => s.Label));

    /// <summary>
    /// Pairs block sections: the first sections always pair; the rest align by LCS on their labels,
    /// pairing leftovers in order, so inserting an <c>else</c> branch doesn't shift every later one.
    /// </summary>
    private static List<(int? Old, int? New)> AlignSections(List<SequenceSection> a, List<SequenceSection> b)
    {
        var pairs = new List<(int?, int?)> { (0, 0) };
        int n = a.Count - 1, m = b.Count - 1;
        var lcs = new int[n + 1, m + 1];
        for (var i = n - 1; i >= 0; i--)
        {
            for (var j = m - 1; j >= 0; j--)
            {
                lcs[i, j] = a[i + 1].Label == b[j + 1].Label ? lcs[i + 1, j + 1] + 1 : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
            }
        }

        var gapOld = new List<int>();
        var gapNew = new List<int>();
        void Flush()
        {
            var k = 0;
            for (; k < Math.Min(gapOld.Count, gapNew.Count); k++)
            {
                pairs.Add((gapOld[k], gapNew[k]));
            }

            pairs.AddRange(gapOld.Skip(k).Select(i => ((int?)i, (int?)null)));
            pairs.AddRange(gapNew.Skip(k).Select(j => ((int?)null, (int?)j)));
            gapOld.Clear();
            gapNew.Clear();
        }

        int x = 0, y = 0;
        while (x < n || y < m)
        {
            if (x < n && y < m && a[x + 1].Label == b[y + 1].Label)
            {
                Flush();
                pairs.Add((x + 1, y + 1));
                x++;
                y++;
            }
            else if (y < m && (x == n || lcs[x, y + 1] >= lcs[x + 1, y]))
            {
                gapNew.Add(++y);
            }
            else
            {
                gapOld.Add(++x);
            }
        }

        Flush();
        return pairs;
    }

    /// <summary>Reports an added or removed statement and, for blocks, everything inside it.</summary>
    private static void AddWhole(SequenceItem item, ChangeKind change, List<ElementDiff> output)
    {
        var removed = change == ChangeKind.Removed;
        output.Add(new ElementDiff(
            KindOf(item),
            removed ? IdOf(item) : null,
            removed ? null : IdOf(item),
            change,
            [],
            removed ? item.RenderIndex : null,
            removed ? null : item.RenderIndex));

        foreach (var child in item.Sections.SelectMany(s => s.Items))
        {
            AddWhole(child, change, output);
        }
    }

    private static string Key(SequenceItem item) => item.Kind switch
    {
        SequenceItemKind.Message => string.Join(Separator, "M", item.From, item.To, item.Arrow, item.Text),
        SequenceItemKind.Note => string.Join(Separator, "N", item.Placement, string.Join(",", item.Participants), item.Text),
        SequenceItemKind.Block => string.Join(Separator, "B", item.BlockKind, item.Text),
        _ => string.Join(Separator, item.Kind.ToString(), item.Participants[0]),
    };

    private static bool Pairable(SequenceItem o, SequenceItem n) =>
        o.Kind == n.Kind && o.Kind switch
        {
            SequenceItemKind.Message => o.From == n.From && o.To == n.To,
            SequenceItemKind.Note => o.Participants.SequenceEqual(n.Participants),
            SequenceItemKind.Block => o.BlockKind == n.BlockKind,
            _ => false, // activations either match exactly or are added/removed
        };

    private static ElementKind KindOf(SequenceItem item) => item.Kind switch
    {
        SequenceItemKind.Message => ElementKind.Message,
        SequenceItemKind.Note => ElementKind.Note,
        SequenceItemKind.Block => ElementKind.Block,
        _ => ElementKind.Activation,
    };

    /// <summary>A readable ID for the change list, such as <c>A-&gt;&gt;B: Login</c> or <c>loop Every minute</c>.</summary>
    private static string IdOf(SequenceItem item) => item.Kind switch
    {
        SequenceItemKind.Message => item.Text.Length == 0
            ? $"{item.From}{item.Arrow}{item.ActivationMarker}{item.To}"
            : $"{item.From}{item.Arrow}{item.ActivationMarker}{item.To}: {Shorten(item.Text)}",
        SequenceItemKind.Note => $"note {item.Placement} {string.Join(",", item.Participants)}: {Shorten(item.Text)}",
        SequenceItemKind.Block => $"{item.BlockKind} {Shorten(item.Text)}".TrimEnd(),
        SequenceItemKind.Activate => $"activate {item.Participants[0]}",
        _ => $"deactivate {item.Participants[0]}",
    };

    private static string Shorten(string text) => text.Length <= MaxIdTextLength ? text : text[..(MaxIdTextLength - 1)] + "…";

    private static ChangeKind Classify(List<PropertyChange> props) =>
        props.Any(p => !p.IsStyling) ? ChangeKind.Modified
        : props.Count > 0 ? ChangeKind.StyleChanged
        : ChangeKind.Unchanged;

    private static void AddIfDifferent(List<PropertyChange> props, string name, string oldValue, string newValue, bool styling)
    {
        if (!string.Equals(oldValue, newValue, StringComparison.Ordinal))
        {
            props.Add(new PropertyChange(name, oldValue, newValue, styling));
        }
    }
}
