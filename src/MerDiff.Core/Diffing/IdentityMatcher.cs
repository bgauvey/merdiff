namespace MerDiff.Core.Diffing;

/// <summary>
/// Matches elements across versions: first by identical ID, then the remaining ones by exact
/// label, but only where that label is unique on both sides (one-to-one). Label matches are renames.
/// </summary>
internal static class IdentityMatcher
{
    /// <summary>Matches old IDs to new IDs.</summary>
    /// <param name="oldIds">Element IDs in the old version.</param>
    /// <param name="newIds">Element IDs in the new version.</param>
    /// <param name="oldLabel">Returns the label of an old element.</param>
    /// <param name="newLabel">Returns the label of a new element.</param>
    /// <returns>The matched pairs and which of them are renames.</returns>
    public static IdentityMatch Match(
        IEnumerable<string> oldIds,
        IEnumerable<string> newIds,
        Func<string, string> oldLabel,
        Func<string, string> newLabel)
    {
        var newSet = new HashSet<string>(newIds, StringComparer.Ordinal);
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        var leftoverOld = new List<string>();

        foreach (var id in oldIds)
        {
            if (newSet.Contains(id))
            {
                map[id] = id;
            }
            else
            {
                leftoverOld.Add(id);
            }
        }

        var leftoverNew = newSet.Where(id => !map.ContainsKey(id));
        var oldByLabel = UniqueByLabel(leftoverOld, oldLabel);
        var newByLabel = UniqueByLabel(leftoverNew, newLabel);

        var renamed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (label, oldId) in oldByLabel.OrderBy(kv => kv.Value, StringComparer.Ordinal))
        {
            if (newByLabel.TryGetValue(label, out var newId))
            {
                map[oldId] = newId;
                renamed.Add(oldId);
            }
        }

        return new IdentityMatch(map, renamed);
    }

    private static Dictionary<string, string> UniqueByLabel(IEnumerable<string> ids, Func<string, string> label) =>
        ids.GroupBy(label, StringComparer.Ordinal)
            .Where(g => g.Count() == 1)
            .ToDictionary(g => g.Key, g => g.Single(), StringComparer.Ordinal);
}
