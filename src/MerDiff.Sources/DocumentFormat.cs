namespace MerDiff.Sources;

/// <summary>The format of a loaded file, decided by its extension.</summary>
public enum DocumentFormat
{
    /// <summary>A Mermaid file (<c>.mmd</c>, <c>.mermaid</c>): the whole file is one diagram.</summary>
    Mermaid,

    /// <summary>A Markdown file (<c>.md</c>, <c>.markdown</c>) that may embed several Mermaid blocks.</summary>
    Markdown,
}
