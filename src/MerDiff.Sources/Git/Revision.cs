namespace MerDiff.Sources.Git;

/// <summary>A version of the repository that a file can be read from.</summary>
/// <param name="Kind">What the revision points at.</param>
/// <param name="Key">
/// A stable identifier: <c>HEAD</c>, a canonical reference name such as <c>refs/heads/main</c>, a
/// commit SHA, or a fixed key for the working copy and the index.
/// </param>
/// <param name="DisplayName">A short name for pickers, such as <c>main</c> or <c>a1b2c3d Fix login</c>.</param>
/// <param name="Sha">The commit SHA, or null for the working copy and the index.</param>
/// <param name="When">The commit's author date, or null for the working copy and the index.</param>
/// <param name="Summary">The commit message's first line, or null.</param>
/// <param name="FilePath">
/// For entries in a file's history: the file's path at that commit, set only when it differs from the
/// current path because the file was renamed. Null means "use the path being compared".
/// </param>
public sealed record Revision(
    RevisionKind Kind,
    string Key,
    string DisplayName,
    string? Sha = null,
    DateTimeOffset? When = null,
    string? Summary = null,
    string? FilePath = null)
{
    /// <summary>The working copy: the files on disk.</summary>
    public static Revision WorkingCopy { get; } = new(RevisionKind.WorkingCopy, "worktree", "Working copy");

    /// <summary>The staging area (index).</summary>
    public static Revision Staged { get; } = new(RevisionKind.Staged, "index", "Staged");

    /// <summary>The first seven characters of <see cref="Sha"/>, or null.</summary>
    public string? ShortSha => Sha?[..Math.Min(7, Sha.Length)];

    /// <summary>Whether this revision is a commit snapshot rather than the working copy or the index.</summary>
    public bool IsCommit => Kind is not (RevisionKind.WorkingCopy or RevisionKind.Staged);
}
