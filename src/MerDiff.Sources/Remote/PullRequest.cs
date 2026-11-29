using MerDiff.Sources.Git;

namespace MerDiff.Sources.Remote;

/// <summary>A pull request and the diagram files it changes.</summary>
/// <param name="Number">The pull request number or ID.</param>
/// <param name="Title">The pull request title.</param>
/// <param name="WebUrl">The pull request's web page.</param>
/// <param name="Base">
/// The old side: the merge base of the target branch and the pull request, so changes made to the
/// target branch after the pull request was opened don't show up as part of it.
/// </param>
/// <param name="Head">The new side: the pull request's latest commit.</param>
/// <param name="Changes">The Mermaid and Markdown files the pull request changes.</param>
public sealed record PullRequest(int Number, string Title, string WebUrl, Revision Base, Revision Head, IReadOnlyList<DiagramFileChange> Changes);
