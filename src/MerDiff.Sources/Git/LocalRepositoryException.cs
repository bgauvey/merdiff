namespace MerDiff.Sources.Git;

/// <summary>Thrown when a local repository can't be opened or read.</summary>
public sealed class LocalRepositoryException : Exception
{
    /// <summary>Creates an exception with a message suitable for showing to the user.</summary>
    /// <param name="error">Why the operation failed.</param>
    /// <param name="message">A message suitable for showing to the user.</param>
    /// <param name="innerException">The underlying exception, if any.</param>
    public LocalRepositoryException(LocalRepositoryError error, string message, Exception? innerException = null)
        : base(message, innerException) => Error = error;

    /// <summary>Why the operation failed.</summary>
    public LocalRepositoryError Error { get; }
}
