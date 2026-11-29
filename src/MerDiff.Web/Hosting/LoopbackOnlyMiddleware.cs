using System.Net;

namespace MerDiff.Web.Hosting;

/// <summary>
/// Refuses requests that don't come from this machine. MerDiff reads files and repositories on
/// this machine, so it must never answer the network, even if it is started with a public address.
/// </summary>
public sealed class LoopbackOnlyMiddleware
{
    private readonly RequestDelegate _next;

    /// <summary>Creates the middleware.</summary>
    /// <param name="next">The rest of the pipeline.</param>
    public LoopbackOnlyMiddleware(RequestDelegate next) => _next = next;

    /// <summary>Lets loopback requests through and answers everything else with 403.</summary>
    /// <param name="context">The request.</param>
    /// <returns>A task that completes when the request has been handled.</returns>
    public Task InvokeAsync(HttpContext context)
    {
        var remote = context.Connection.RemoteIpAddress;
        if (remote is not null && !IPAddress.IsLoopback(remote.IsIPv4MappedToIPv6 ? remote.MapToIPv4() : remote))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        return _next(context);
    }
}
