namespace MerDiff.Sources.Remote;

/// <summary>Basic facts about a remote repository.</summary>
/// <param name="Name">A short display name, such as <c>owner/repo</c>.</param>
/// <param name="DefaultBranch">The default branch's name, such as <c>main</c>.</param>
/// <param name="WebUrl">The repository's web page.</param>
public sealed record RemoteRepository(string Name, string DefaultBranch, string WebUrl);
