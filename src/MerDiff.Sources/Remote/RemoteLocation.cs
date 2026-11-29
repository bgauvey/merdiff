namespace MerDiff.Sources.Remote;

/// <summary>A repository (and optionally a pull request or file in it) parsed from a URL.</summary>
/// <param name="Provider">Which provider hosts the repository.</param>
/// <param name="Owner">GitHub: the user or organization. Azure DevOps: the organization.</param>
/// <param name="Project">Azure DevOps: the project. GitHub: null.</param>
/// <param name="Repository">The repository name.</param>
/// <param name="PullRequest">The pull request number when the URL points at one, otherwise null.</param>
/// <param name="Path">The file path when the URL points at a file, otherwise null.</param>
/// <param name="Ref">The branch, tag or commit in a file URL, otherwise null.</param>
public sealed record RemoteLocation(
    RemoteProvider Provider,
    string Owner,
    string? Project,
    string Repository,
    int? PullRequest = null,
    string? Path = null,
    string? Ref = null)
{
    /// <summary>A short name such as <c>owner/repo</c> or <c>org/project/repo</c>.</summary>
    public string DisplayName => Project is null ? $"{Owner}/{Repository}" : $"{Owner}/{Project}/{Repository}";

    /// <summary>The repository's web page.</summary>
    public string WebUrl => Provider == RemoteProvider.GitHub
        ? $"https://github.com/{Owner}/{Repository}"
        : $"https://dev.azure.com/{Uri.EscapeDataString(Owner)}/{Uri.EscapeDataString(Project!)}/_git/{Uri.EscapeDataString(Repository)}";
}
