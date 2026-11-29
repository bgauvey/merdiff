namespace MerDiff.Sources;

/// <summary>Why a file couldn't be loaded.</summary>
public enum DocumentLoadError
{
    /// <summary>The file extension isn't one MerDiff reads.</summary>
    UnsupportedExtension,

    /// <summary>The file is larger than the allowed size.</summary>
    TooLarge,

    /// <summary>The file isn't valid UTF-8 or UTF-16 text, or contains binary data.</summary>
    NotText,
}
