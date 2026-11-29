namespace MerDiff.Core.Diffing;

/// <summary>The result of <see cref="IdentityMatcher.Match"/>: which old IDs correspond to which new IDs.</summary>
/// <param name="OldToNew">Matched old ID to new ID. Unmatched old IDs are absent.</param>
/// <param name="RenamedOldIds">Old IDs that were matched by label rather than by identical ID.</param>
internal sealed record IdentityMatch(IReadOnlyDictionary<string, string> OldToNew, IReadOnlySet<string> RenamedOldIds)
{
    /// <summary>The reverse of <see cref="OldToNew"/>: matched new ID to old ID.</summary>
    public IReadOnlyDictionary<string, string> NewToOld { get; } =
        OldToNew.ToDictionary(kv => kv.Value, kv => kv.Key, StringComparer.Ordinal);
}
