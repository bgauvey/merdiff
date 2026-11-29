using LibGit2Sharp;

namespace MerDiff.Sources.Tests;

/// <summary>A throwaway Git repository in a temporary folder, for tests. Deleted on dispose.</summary>
internal sealed class GitTestRepository : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);
    private int _commits;

    /// <summary>Creates and initializes an empty repository.</summary>
    /// <param name="bare">True for a repository without a working copy.</param>
    public GitTestRepository(bool bare = false)
    {
        Root = Path.Combine(Path.GetTempPath(), "merdiff-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
        Repository.Init(Root, bare);
        Repo = new Repository(Root);
    }

    /// <summary>The repository folder.</summary>
    public string Root { get; }

    /// <summary>The LibGit2Sharp handle, for setting up state.</summary>
    public Repository Repo { get; }

    /// <summary>Writes a file in the working copy, creating folders as needed.</summary>
    /// <param name="path">Repository-relative path.</param>
    /// <param name="content">The file content.</param>
    public void Write(string path, string content)
    {
        var full = Path.Combine(Root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
    }

    /// <summary>Stages the given paths.</summary>
    /// <param name="paths">Repository-relative paths.</param>
    public void Stage(params string[] paths) => Commands.Stage(Repo, paths);

    /// <summary>Stages everything and commits it, with a fixed author and increasing timestamps.</summary>
    /// <param name="message">The commit message.</param>
    /// <param name="sameTimestamp">True to reuse the first commit's timestamp, as quick successive commits do.</param>
    /// <returns>The new commit.</returns>
    public Commit CommitAll(string message, bool sameTimestamp = false)
    {
        Commands.Stage(Repo, "*");
        var signature = new Signature("Test", "test@example.com", sameTimestamp ? Start : Start.AddMinutes(_commits++));
        return Repo.Commit(message, signature, signature);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Repo.Dispose();
        foreach (var file in Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal); // Git object files are read-only on some platforms
        }

        Directory.Delete(Root, recursive: true);
    }
}
