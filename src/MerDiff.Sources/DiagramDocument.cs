namespace MerDiff.Sources;

/// <summary>A loaded file and the Mermaid diagrams found in it.</summary>
/// <param name="FileName">The file name (or path) shown to the user.</param>
/// <param name="Format">Whether the file is Mermaid or Markdown.</param>
/// <param name="Content">The full decoded file text, unchanged.</param>
/// <param name="Blocks">
/// The diagrams in the file, in order. A Mermaid file always has exactly one; a Markdown file
/// may have none.
/// </param>
public sealed record DiagramDocument(
    string FileName,
    DocumentFormat Format,
    string Content,
    IReadOnlyList<MermaidBlock> Blocks);
