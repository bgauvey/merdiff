using MerDiff.Sources.Git;

namespace MerDiff.Web.Services;

/// <summary>Describes a compared version for export titles and reports.</summary>
public static class SourceLabel
{
    /// <summary>
    /// Describes a file at a revision, such as <c>docs/flow.mmd at main (a1b2c3d) in my-repo</c> or
    /// <c>docs/flow.mmd in the working copy of my-repo</c>.
    /// </summary>
    /// <param name="repository">The repository's display name, or null.</param>
    /// <param name="revision">The revision, or null.</param>
    /// <param name="path">The file path, or null when the file doesn't exist on that side.</param>
    /// <returns>The description, or null when there's nothing to describe.</returns>
    public static string? For(string? repository, Revision? revision, string? path)
    {
        if (revision is null || path is null)
        {
            return null;
        }

        var filePath = revision.FilePath ?? path;
        var repo = repository is null ? "" : $" in {repository}";
        return revision.Kind switch
        {
            RevisionKind.WorkingCopy => $"{filePath} in the working copy{(repository is null ? "" : $" of {repository}")}",
            RevisionKind.Staged => $"{filePath} as staged{repo}",
            RevisionKind.Commit => $"{filePath} at {revision.DisplayName}{repo}",
            _ => $"{filePath} at {revision.DisplayName}{(revision.ShortSha is { } sha ? $" ({sha})" : "")}{repo}",
        };
    }
}
