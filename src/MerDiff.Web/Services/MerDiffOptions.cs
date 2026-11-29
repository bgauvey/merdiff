namespace MerDiff.Web.Services;

/// <summary>Settings from the <c>MerDiff</c> configuration section.</summary>
public sealed class MerDiffOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "MerDiff";

    /// <summary>
    /// A repository to open when Local Repo mode starts. Set from the first command-line argument
    /// (<c>merdiff &lt;path&gt;</c>) or <c>MerDiff:DefaultRepository</c>.
    /// </summary>
    public string? DefaultRepository { get; set; }
}
