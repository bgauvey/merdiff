using Microsoft.AspNetCore.WebUtilities;

namespace MerDiff.Web.Hosting;

/// <summary>
/// Lets a request through only when it carries the launch key: in the query string on the first
/// visit (which then moves it to a cookie and redirects to a clean URL), or in the cookie after that.
/// Everything else gets 403.
/// </summary>
/// <remarks>
/// The cookie is <c>HttpOnly</c> and <c>SameSite=Strict</c> and belongs to the exact host and port
/// MerDiff listens on, so other websites can't make the browser send it, and other programs on
/// the machine don't know the key.
/// </remarks>
public sealed class LaunchTokenMiddleware
{
    private const string BlockedPage = """
        <!doctype html><html lang="en"><meta charset="utf-8"><title>MerDiff</title>
        <body style="font: 14px 'Segoe UI', system-ui, sans-serif; margin: 3rem; color: #1f1f1f">
        <h1 style="font-size: 18px">Open MerDiff from its link</h1>
        <p>For your safety, MerDiff only answers the link it printed when it started.
        Copy that link from the terminal where you ran <code>merdiff</code>, or start it again.</p>
        </body></html>
        """;

    private readonly RequestDelegate _next;
    private readonly LaunchToken _token;

    /// <summary>Creates the middleware.</summary>
    /// <param name="next">The rest of the pipeline.</param>
    /// <param name="token">This launch's key.</param>
    public LaunchTokenMiddleware(RequestDelegate next, LaunchToken token)
    {
        _next = next;
        _token = token;
    }

    /// <summary>Checks the request's key.</summary>
    /// <param name="context">The request.</param>
    /// <returns>A task that completes when the request has been handled.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        if (!_token.Required || _token.Matches(context.Request.Cookies[LaunchToken.CookieName]))
        {
            await _next(context);
            return;
        }

        if (_token.Matches(context.Request.Query[LaunchToken.QueryName]))
        {
            context.Response.Cookies.Append(LaunchToken.CookieName, _token.Value, new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Strict,
                Path = "/",
                IsEssential = true,
            });

            // Drop the key from the address bar and history.
            var query = context.Request.Query
                .Where(q => q.Key != LaunchToken.QueryName)
                .ToDictionary(q => q.Key, q => (string?)q.Value.ToString());
            context.Response.Redirect(QueryHelpers.AddQueryString(context.Request.PathBase + context.Request.Path, query));
            return;
        }

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.WriteAsync(BlockedPage);
    }
}
