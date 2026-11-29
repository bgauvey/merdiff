using MerDiff.Core;
using MerDiff.Core.Diffing;

namespace MerDiff.Web.Services;

/// <summary>Turns a sequence diagram diff into the SVG highlights for one side.</summary>
public static class SequenceMarks
{
    /// <summary>Lists the elements to highlight on one side.</summary>
    /// <param name="diff">A sequence diagram diff.</param>
    /// <param name="side">
    /// Which side is being drawn. The old side shows removed, modified and styling changes; the new
    /// side shows added, modified and styling changes.
    /// </param>
    /// <returns>The marks; empty for other diagram types.</returns>
    public static IReadOnlyList<SvgMark> For(DiagramDiff diff, DiffSide side)
    {
        if (diff.Type != DiagramType.Sequence)
        {
            return [];
        }

        var marks = new List<SvgMark>();
        foreach (var e in diff.Changes)
        {
            var (id, index) = side == DiffSide.Old ? (e.OldId, e.OldIndex) : (e.NewId, e.NewIndex);
            if (id is null || e.Kind == ElementKind.Activation)
            {
                continue; // not on this side, or not drawn as its own element
            }

            marks.Add(new SvgMark(e.Kind.ToString().ToLowerInvariant(), id, index, e.Change.ToString().ToLowerInvariant()));
        }

        return marks;
    }
}
