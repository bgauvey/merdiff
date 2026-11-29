namespace MerDiff.Sources.Git;

/// <summary>Why a local repository operation failed.</summary>
public enum LocalRepositoryError
{
    /// <summary>The folder doesn't exist.</summary>
    NotFound,

    /// <summary>The folder isn't inside a Git repository.</summary>
    NotARepository,

    /// <summary>The path is empty, absolute, leaves the repository, or is a symbolic link.</summary>
    InvalidPath,

    /// <summary>The branch, tag or commit no longer exists.</summary>
    RevisionNotFound,

    /// <summary>The file doesn't exist in that revision.</summary>
    FileNotFound,

    /// <summary>The working copy or index was requested from a bare repository.</summary>
    NoWorkingCopy,
}
