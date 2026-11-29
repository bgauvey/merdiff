namespace MerDiff.Sources.Remote;

/// <summary>The diagram files in a remote revision.</summary>
/// <param name="Paths">Repository-relative paths with <c>/</c> separators, sorted.</param>
/// <param name="Truncated">True when the provider returned only part of a very large repository's file tree.</param>
public sealed record RemoteFileList(IReadOnlyList<string> Paths, bool Truncated);
