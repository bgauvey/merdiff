namespace MerDiff.Sources.Git;

/// <summary>A diagram file that differs between two revisions.</summary>
/// <param name="Status">How the file changed.</param>
/// <param name="OldPath">The path in the old revision, or null when the file was added.</param>
/// <param name="NewPath">The path in the new revision, or null when the file was deleted.</param>
public sealed record DiagramFileChange(FileChangeStatus Status, string? OldPath, string? NewPath)
{
    /// <summary>The new path, or the old one for deleted files.</summary>
    public string Path => NewPath ?? OldPath ?? throw new InvalidOperationException("Change has no path.");
}
