namespace MerDiff.Sources.Git;

/// <summary>How a file changed between two revisions.</summary>
public enum FileChangeStatus
{
    /// <summary>The file exists only in the new revision.</summary>
    Added,

    /// <summary>The file exists only in the old revision.</summary>
    Deleted,

    /// <summary>The file's content changed.</summary>
    Modified,

    /// <summary>The file moved to a new path (its content may also have changed).</summary>
    Renamed,
}
