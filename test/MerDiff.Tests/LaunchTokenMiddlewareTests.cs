using System.Net;
using MerDiff.Web.Hosting;
using Microsoft.AspNetCore.Http;

namespace MerDiff.Tests;

/// <summary>Tests for the launch key check, the loopback check and the launch link.</summary>
public class LaunchTokenMiddlewareTests
{
    private static readonly LaunchToken Token = new("s3cret-key", required: true);

    private static async Task<(HttpContext Context, bool Passed)> Send(LaunchToken token, string path, string query = "", string? cookie = null)
    {
        var passed = false;
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Request.QueryString = new QueryString(query);
        if (cookie is not null)
        {
            context.Request.Headers.Cookie = $"{LaunchToken.CookieName}={cookie}";
        }

        context.Response.Body = new MemoryStream();
        await new LaunchTokenMiddleware(_ => { passed = true; return Task.CompletedTask; }, token).InvokeAsync(context);
        return (context, passed);
    }

    [Fact]
    public async Task Refuses_requests_without_the_key()
    {
        var (context, passed) = await Send(Token, "/repo");
        Assert.False(passed);
        Assert.Equal(403, context.Response.StatusCode);
    }

    [Fact]
    public async Task Refuses_a_wrong_key_in_the_query_or_cookie()
    {
        Assert.False((await Send(Token, "/", "?key=wrong")).Passed);
        Assert.False((await Send(Token, "/", cookie: "wrong")).Passed);
    }

    [Fact]
    public async Task Moves_the_key_to_a_strict_http_only_cookie_and_redirects_to_a_clean_url()
    {
        var (context, passed) = await Send(Token, "/repo", "?key=s3cret-key&tab=one");

        Assert.False(passed);
        Assert.Equal(302, context.Response.StatusCode);
        Assert.Equal("/repo?tab=one", context.Response.Headers.Location.ToString());
        var setCookie = context.Response.Headers.SetCookie.ToString();
        Assert.Contains($"{LaunchToken.CookieName}=s3cret-key", setCookie);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", setCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Lets_requests_with_the_cookie_through()
    {
        Assert.True((await Send(Token, "/_blazor", cookie: "s3cret-key")).Passed);
    }

    [Fact]
    public async Task Lets_everything_through_when_the_key_is_not_required()
    {
        Assert.True((await Send(new LaunchToken("x", required: false), "/")).Passed);
    }

    [Fact]
    public void Random_keys_are_long_url_safe_and_different_each_time()
    {
        var a = LaunchToken.Create(required: true).Value;
        var b = LaunchToken.Create(required: true).Value;
        Assert.NotEqual(a, b);
        Assert.True(a.Length >= 43);
        Assert.Matches("^[A-Za-z0-9_-]+$", a);
    }

    [Theory]
    [InlineData("127.0.0.1", true)]
    [InlineData("::1", true)]
    [InlineData("::ffff:127.0.0.1", true)]
    [InlineData("192.168.1.20", false)]
    public async Task Loopback_check_refuses_other_machines(string address, bool allowed)
    {
        var passed = false;
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(address);
        await new LoopbackOnlyMiddleware(_ => { passed = true; return Task.CompletedTask; }).InvokeAsync(context);

        Assert.Equal(allowed, passed);
        Assert.Equal(allowed ? 200 : 403, context.Response.StatusCode);
    }

    [Fact]
    public void Launch_link_carries_the_key_only_when_required()
    {
        Assert.Equal("http://127.0.0.1:5000/repo?key=s3cret-key", LaunchUrl.Build("http://127.0.0.1:5000", "repo", Token));
        Assert.Equal("http://localhost:5073/", LaunchUrl.Build("http://localhost:5073/", "", new LaunchToken("x", required: false)));
    }

    [Fact]
    public void Picks_a_loopback_address_to_show()
    {
        Assert.Equal("http://127.0.0.1:5000", LaunchUrl.PickAddress(["http://[::]:5000"]));
        Assert.Equal("http://127.0.0.1:61234", LaunchUrl.PickAddress(["http://127.0.0.1:61234"]));
        Assert.Null(LaunchUrl.PickAddress([]));
    }
}
