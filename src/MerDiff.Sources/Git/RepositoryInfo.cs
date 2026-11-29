namespace MerDiff.Sources.Git;

/// <summary>Basic facts about an opened repository.</summary>
/// <param name="RootPath">The working directory, or the <c>.git</c> directory for a bare repository.</param>
/// <param name="Name">The repository folder's name.</param>
/// <param name="IsBare">True when the repository has no working copy.</param>
/// <param name="CurrentBranch">The checked-out branch, or null when <c>HEAD</c> is detached.</param>
/// <param name="HasCommits">False for a new repository whose <c>HEAD</c> has no commit yet.</param>
public sealed record RepositoryInfo(string RootPath, string Name, bool IsBare, string? CurrentBranch, bool HasCommits);
