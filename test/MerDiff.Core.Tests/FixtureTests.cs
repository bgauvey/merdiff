using System.Text.Json;
using MerDiff.Core.Diffing;

namespace MerDiff.Core.Tests;

/// <summary>
/// Runs every fixture folder under <c>test/fixtures/&lt;type&gt;/&lt;case&gt;/</c>. Each folder holds
/// <c>old.mmd</c>, <c>new.mmd</c> and <c>expected.json</c> listing every change. Unchanged elements
/// are left out of <c>expected.json</c>, and order doesn't matter.
/// </summary>
public class FixtureTests
{
    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "fixtures");

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static TheoryData<string> Cases()
    {
        var data = new TheoryData<string>();
        foreach (var dir in Directory.EnumerateDirectories(Root, "*", SearchOption.AllDirectories)
                     .Where(d => File.Exists(Path.Combine(d, "expected.json")))
                     .Order(StringComparer.Ordinal))
        {
            data.Add(Path.GetRelativePath(Root, dir).Replace('\\', '/'));
        }

        return data;
    }

    [Fact]
    public void Fixtures_are_present()
    {
        Assert.NotEmpty(Cases());
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Fixture_matches_expected_changes(string fixture)
    {
        var dir = Path.Combine(Root, fixture);
        var expected = JsonSerializer.Deserialize<FixtureExpectation>(File.ReadAllText(Path.Combine(dir, "expected.json")), Json)
                       ?? throw new InvalidOperationException("expected.json is empty");

        var outcome = DiffEngine.Compare(
            File.ReadAllText(Path.Combine(dir, "old.mmd")),
            File.ReadAllText(Path.Combine(dir, "new.mmd")));

        var diff = Assert.IsType<DiffOutcome.Compared>(outcome).Diff;

        Assert.Equal(
            expected.Changes.Select(Describe).Order(StringComparer.Ordinal),
            diff.Changes.Select(Describe).Order(StringComparer.Ordinal));
        Assert.Equal(
            expected.DiagramChanges.Order(StringComparer.Ordinal),
            diff.DiagramChanges.Select(p => p.Property).Order(StringComparer.Ordinal));
    }

    private static string Describe(FixtureExpectedChange c) =>
        Describe(c.Element, c.OldId, c.Id, c.Change, c.Properties);

    private static string Describe(ElementDiff e) =>
        Describe(
            e.Kind.ToString(),
            e.OldId is not null && e.NewId is not null && e.OldId != e.NewId ? e.OldId : null,
            e.Id,
            e.Change.ToString(),
            e.Properties.Select(p => p.Property).ToList());

    private static string Describe(string element, string? oldId, string id, string change, IEnumerable<string> props)
    {
        var ids = oldId is null ? id : $"{oldId} => {id}";
        var list = string.Join(", ", props.Order(StringComparer.Ordinal));
        return $"{element.ToLowerInvariant()} {ids}: {change.ToLowerInvariant()} [{list}]";
    }
}
