namespace MerDiff.Sources;

/// <summary>Thrown when a file can't be loaded as a Mermaid or Markdown document.</summary>
public sealed class DocumentLoadException : Exception
{
    /// <summary>Creates an exception for a file that couldn't be loaded.</summary>
    /// <param name="error">Why the file couldn't be loaded.</param>
    /// <param name="fileName">The file's name.</param>
    /// <param name="message">A message suitable for showing to the user.</param>
    /// <param name="innerException">The underlying exception, if any.</param>
    public DocumentLoadException(DocumentLoadError error, string fileName, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Error = error;
        FileName = fileName;
    }

    /// <summary>Why the file couldn't be loaded.</summary>
    public DocumentLoadError Error { get; }

    /// <summary>The file's name.</summary>
    public string FileName { get; }
}
