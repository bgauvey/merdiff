namespace MerDiff.Sources.Remote;

/// <summary>Thrown when a remote repository can't be read. The message never contains the token.</summary>
public sealed class RemoteSourceException : Exception
{
    /// <summary>Creates an exception with a message suitable for showing to the user.</summary>
    /// <param name="error">Why the request failed.</param>
    /// <param name="message">A message suitable for showing to the user.</param>
    /// <param name="innerException">The underlying exception, if any.</param>
    public RemoteSourceException(RemoteSourceError error, string message, Exception? innerException = null)
        : base(message, innerException) => Error = error;

    /// <summary>Why the request failed.</summary>
    public RemoteSourceError Error { get; }
}
