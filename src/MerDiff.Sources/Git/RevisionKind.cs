namespace MerDiff.Sources.Git;

/// <summary>What a <see cref="Revision"/> points at.</summary>
public enum RevisionKind
{
    /// <summary>The files on disk, including uncommitted changes.</summary>
    WorkingCopy,

    /// <summary>The staging area (index): what the next commit would contain.</summary>
    Staged,

    /// <summary>The commit <c>HEAD</c> points at.</summary>
    Head,

    /// <summary>The tip of a local or remote-tracking branch.</summary>
    Branch,

    /// <summary>The commit a tag points at.</summary>
    Tag,

    /// <summary>A specific commit.</summary>
    Commit,
}
