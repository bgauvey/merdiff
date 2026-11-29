using System.Text.Json;

namespace MerDiff.Web.Services;

/// <summary>
/// Remembers the repositories opened most recently, newest first, in a small JSON file in the
/// user's application-data folder. Only folder paths are stored.
/// </summary>
public sealed class RecentRepositoryStore
{
    /// <summary>The most repositories remembered.</summary>
    public const int MaxEntries = 10;

    private readonly string _filePath;
    private readonly Lock _gate = new();

    /// <summary>Creates a store backed by the given file.</summary>
    /// <param name="filePath">The JSON file to read and write. Its folder is created when needed.</param>
    public RecentRepositoryStore(string filePath) => _filePath = filePath;

    /// <summary>The default file: <c>MerDiff/recent-repositories.json</c> in the user's application-data folder.</summary>
    public static string DefaultFilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MerDiff", "recent-repositories.json");

    /// <summary>Returns the remembered repository paths, newest first.</summary>
    /// <returns>The paths. Empty when nothing is stored or the file can't be read.</returns>
    public IReadOnlyList<string> GetAll()
    {
        lock (_gate)
        {
            return Read();
        }
    }

    /// <summary>Moves a repository to the front of the list, adding it if needed.</summary>
    /// <param name="path">The repository's root folder.</param>
    public void Add(string path)
    {
        lock (_gate)
        {
            var list = Read().Where(p => !string.Equals(p, path, StringComparison.Ordinal)).Prepend(path).Take(MaxEntries).ToList();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
                var temp = _filePath + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(list));
                File.Move(temp, _filePath, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Remembering recent repositories is a convenience; never fail the user's action over it.
            }
        }
    }

    private List<string> Read()
    {
        try
        {
            return File.Exists(_filePath)
                ? JsonSerializer.Deserialize<List<string>>(File.ReadAllText(_filePath))?.Where(p => !string.IsNullOrWhiteSpace(p)).ToList() ?? []
                : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }
}
