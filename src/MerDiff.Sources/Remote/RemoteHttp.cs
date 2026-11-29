using System.Net;
using System.Text.Json;
using MerDiff.Sources.Git;

namespace MerDiff.Sources.Remote;

/// <summary>Shared request helpers for the remote sources.</summary>
internal static class RemoteHttp
{
    /// <summary>The User-Agent sent to providers: a generic client name, nothing about the user.</summary>
    public const string UserAgent = "MerDiff";

    /// <summary>Sends a GET request and returns the response, mapping network failures.</summary>
    /// <param name="http">The client.</param>
    /// <param name="request">The request; must be a GET.</param>
    /// <param name="provider">The provider name for messages.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The response. The caller checks the status and disposes it.</returns>
    public static async Task<HttpResponseMessage> SendAsync(HttpClient http, HttpRequestMessage request, string provider, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Get)
        {
            throw new InvalidOperationException("Remote sources are read only.");
        }

        try
        {
            return await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            throw new RemoteSourceException(RemoteSourceError.Unavailable, $"Couldn't reach {provider}: {ex.Message}", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new RemoteSourceException(RemoteSourceError.Unavailable, $"{provider} didn't respond in time.", ex);
        }
    }

    /// <summary>Parses a successful response's JSON body.</summary>
    /// <param name="response">The response.</param>
    /// <param name="provider">The provider name for messages.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The JSON document. Dispose it when done.</returns>
    public static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response, string provider, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (JsonException ex)
        {
            throw new RemoteSourceException(RemoteSourceError.Unavailable, $"{provider} returned a response MerDiff couldn't read.", ex);
        }
    }

    /// <summary>Reads a file body, refusing anything larger than the limit.</summary>
    /// <param name="response">The response.</param>
    /// <param name="path">The file path for messages.</param>
    /// <param name="maxBytes">The largest file accepted.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The file's bytes.</returns>
    public static async Task<byte[]> ReadLimitedAsync(HttpResponseMessage response, string path, long maxBytes, CancellationToken cancellationToken)
    {
        if (response.Content.Headers.ContentLength > maxBytes)
        {
            throw TooLarge(path, maxBytes);
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken).ConfigureAwait(false)) > 0)
        {
            if (buffer.Length + read > maxBytes)
            {
                throw TooLarge(path, maxBytes);
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }

    /// <summary>Turns file bytes into a document using the shared loader.</summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <param name="path">The file path.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The document.</returns>
    public static async Task<DiagramDocument> ToDocumentAsync(byte[] bytes, string path, CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        return await DiagramDocumentLoader.LoadAsync(stream, path, DiagramDocumentLoader.DefaultMaxBytes, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Builds a commit revision with a <c>a1b2c3d Summary</c> display name.</summary>
    /// <param name="sha">The commit SHA.</param>
    /// <param name="message">The full commit message.</param>
    /// <param name="when">The author date, if known.</param>
    /// <returns>The revision.</returns>
    public static Revision CommitRevision(string sha, string message, DateTimeOffset? when)
    {
        var summary = message.Split('\n', 2)[0].Trim();
        return new Revision(RevisionKind.Commit, sha, $"{sha[..Math.Min(7, sha.Length)]} {summary}", sha, when, summary);
    }

    /// <summary>The status codes every provider maps the same way.</summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="provider">The provider name for messages.</param>
    /// <param name="notFound">The message for 404.</param>
    /// <returns>The exception to throw.</returns>
    public static RemoteSourceException Failure(HttpStatusCode status, string provider, string notFound) => status switch
    {
        HttpStatusCode.Unauthorized => new(RemoteSourceError.Unauthorized,
            $"{provider} rejected the token. Check that it hasn't expired and grants read access."),
        HttpStatusCode.Forbidden => new(RemoteSourceError.Forbidden,
            $"{provider} refused access. Check that the token grants read access to this repository."),
        HttpStatusCode.NotFound => new(RemoteSourceError.NotFound, notFound),
        _ => new(RemoteSourceError.Unavailable, $"{provider} returned an error ({(int)status} {status})."),
    };

    private static DocumentLoadException TooLarge(string path, long maxBytes) =>
        new(DocumentLoadError.TooLarge, path, $"'{path}' is larger than the {DiagramDocumentLoader.FormatSize(maxBytes)} limit.");
}
