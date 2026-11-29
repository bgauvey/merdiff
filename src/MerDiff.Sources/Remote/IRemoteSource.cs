using MerDiff.Sources.Git;

namespace MerDiff.Sources.Remote;

/// <summary>
/// Read-only access to a hosted repository. Implementations only ever send GET requests, and only
/// to their provider's API host.
/// </summary>
/// <remarks>
/// Remote revisions reuse <see cref="Revision"/>: <see cref="RevisionKind.Head"/> is the default
/// branch, branches and tags carry their short names in <see cref="Revision.Key"/>, and every
/// revision carries its commit SHA in <see cref="Revision.Sha"/> when the provider reports it.
/// </remarks>
public interface IRemoteSource
{
    /// <summary>The repository this source reads.</summary>
    RemoteLocation Location { get; }

    /// <summary>Reads the repository's name and default branch, which also checks access.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The repository facts.</returns>
    /// <exception cref="RemoteSourceException">The repository can't be read.</exception>
    Task<RemoteRepository> GetRepositoryAsync(CancellationToken cancellationToken = default);

    /// <summary>Lists the default branch, the other branches and the tags.</summary>
    /// <param name="cancellationToken">Cancels the requests.</param>
    /// <returns>The revisions, default branch first.</returns>
    /// <exception cref="RemoteSourceException">The repository can't be read.</exception>
    Task<IReadOnlyList<Revision>> ListRevisionsAsync(CancellationToken cancellationToken = default);

    /// <summary>Lists the Mermaid and Markdown files in a revision.</summary>
    /// <param name="revision">The revision to list.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The files.</returns>
    /// <exception cref="RemoteSourceException">The revision can't be read.</exception>
    Task<RemoteFileList> ListDiagramFilesAsync(Revision revision, CancellationToken cancellationToken = default);

    /// <summary>Lists the commits that changed a file, newest first, starting from a revision.</summary>
    /// <param name="path">The file path.</param>
    /// <param name="from">The revision to walk history from.</param>
    /// <param name="limit">The most commits to return.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The commits as <see cref="RevisionKind.Commit"/> revisions.</returns>
    /// <exception cref="RemoteSourceException">The history can't be read.</exception>
    Task<IReadOnlyList<Revision>> ListFileHistoryAsync(string path, Revision from, int limit = 50, CancellationToken cancellationToken = default);

    /// <summary>Loads a file from a revision as a diagram document.</summary>
    /// <param name="revision">The revision.</param>
    /// <param name="path">The file path.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The document.</returns>
    /// <exception cref="RemoteSourceException">The file doesn't exist there or can't be read.</exception>
    /// <exception cref="DocumentLoadException">The file is too large, isn't text, or has an unsupported extension.</exception>
    Task<DiagramDocument> LoadDocumentAsync(Revision revision, string path, CancellationToken cancellationToken = default);

    /// <summary>Reads a pull request and the diagram files it changes.</summary>
    /// <param name="number">The pull request number or ID.</param>
    /// <param name="cancellationToken">Cancels the requests.</param>
    /// <returns>The pull request.</returns>
    /// <exception cref="RemoteSourceException">The pull request can't be read.</exception>
    Task<PullRequest> GetPullRequestAsync(int number, CancellationToken cancellationToken = default);
}
