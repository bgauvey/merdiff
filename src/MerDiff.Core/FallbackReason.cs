namespace MerDiff.Core;

/// <summary>Why <see cref="DiffEngine.Compare"/> returned a <see cref="DiffOutcome.Fallback"/>.</summary>
public enum FallbackReason
{
    /// <summary>The two versions are different diagram types.</summary>
    DifferentTypes,

    /// <summary>MerDiff can't diff this diagram type yet.</summary>
    UnsupportedType,

    /// <summary>One side uses syntax outside the supported subset.</summary>
    SyntaxError,
}
