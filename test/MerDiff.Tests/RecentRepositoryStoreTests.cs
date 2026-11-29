using MerDiff.Web.Services;

namespace MerDiff.Tests;

/// <summary>Tests for remembering recently opened repositories.</summary>
public sealed class RecentRepositoryStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "merdiff-tests", Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Combine(_folder, "nested", "recent.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Starts_empty_when_no_file_exists()
    {
        Assert.Empty(new RecentRepositoryStore(FilePath).GetAll());
    }

    [Fact]
    public void Newest_first_without_duplicates_and_persisted()
    {
        var store = new RecentRepositoryStore(FilePath);
        store.Add("/repos/a");
        store.Add("/repos/b");
        store.Add("/repos/a");

        Assert.Equal(["/repos/a", "/repos/b"], store.GetAll());
        Assert.Equal(["/repos/a", "/repos/b"], new RecentRepositoryStore(FilePath).GetAll());
    }

    [Fact]
    public void Keeps_at_most_the_maximum()
    {
        var store = new RecentRepositoryStore(FilePath);
        for (var i = 0; i < RecentRepositoryStore.MaxEntries + 5; i++)
        {
            store.Add($"/repos/{i}");
        }

        var all = store.GetAll();
        Assert.Equal(RecentRepositoryStore.MaxEntries, all.Count);
        Assert.Equal($"/repos/{RecentRepositoryStore.MaxEntries + 4}", all[0]);
    }

    [Fact]
    public void A_corrupt_file_reads_as_empty_and_is_replaced()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, "{ not json");
        var store = new RecentRepositoryStore(FilePath);

        Assert.Empty(store.GetAll());
        store.Add("/repos/a");
        Assert.Equal(["/repos/a"], store.GetAll());
    }
}
