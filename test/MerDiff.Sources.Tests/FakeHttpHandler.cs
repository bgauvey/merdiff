using System.Net;
using System.Text;

namespace MerDiff.Sources.Tests;

/// <summary>Serves canned responses by URL (path and query) and records every request, for testing remote sources.</summary>
internal sealed class FakeHttpHandler : HttpMessageHandler
{
    private readonly List<(Func<Uri, bool> Match, Func<HttpResponseMessage> Respond)> _routes = [];

    /// <summary>Every request sent, in order.</summary>
    public List<HttpRequestMessage> Requests { get; } = [];

    /// <summary>Responds to URLs whose path-and-query starts with <paramref name="prefix"/>.</summary>
    /// <param name="prefix">The start of the path and query, such as <c>/repos/o/r/pulls/1</c>.</param>
    /// <param name="body">The response body.</param>
    /// <param name="status">The status code.</param>
    /// <param name="contentType">The content type.</param>
    /// <param name="headers">Extra response headers.</param>
    /// <returns>This handler, for chaining.</returns>
    public FakeHttpHandler On(string prefix, string body, HttpStatusCode status = HttpStatusCode.OK,
        string contentType = "application/json", params (string Name, string Value)[] headers)
    {
        _routes.Add((uri => Uri.UnescapeDataString(uri.PathAndQuery).StartsWith(prefix, StringComparison.Ordinal), () =>
        {
            var response = new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, contentType) };
            foreach (var (name, value) in headers)
            {
                response.Headers.TryAddWithoutValidation(name, value);
            }

            return response;
        }));
        return this;
    }

    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        // The most recently registered matching route wins, so register general prefixes first.
        var route = _routes.LastOrDefault(r => r.Match(request.RequestUri!));
        return Task.FromResult(route.Respond?.Invoke()
                               ?? new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("{}") });
    }
}
