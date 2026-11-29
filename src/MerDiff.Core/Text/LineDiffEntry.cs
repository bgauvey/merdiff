namespace MerDiff.Core.Text;

/// <summary>One line of a text diff.</summary>
/// <param name="Kind">Whether the line is unchanged, removed or added.</param>
/// <param name="OldLine">1-based line number in the old text, or null for an added line.</param>
/// <param name="NewLine">1-based line number in the new text, or null for a removed line.</param>
/// <param name="Text">The line's text, without its line ending.</param>
public sealed record LineDiffEntry(LineDiffKind Kind, int? OldLine, int? NewLine, string Text);
