using System.Net;
using System.Reflection;
using MerDiff.Web.Components;
using MerDiff.Web.Hosting;
using MerDiff.Web.Services;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

var launch = LaunchOptions.Parse(args);
var version = typeof(LaunchOptions).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "unknown";

if (launch.Error is not null)
{
    Console.Error.WriteLine(launch.Error);
    Console.Error.WriteLine("Run 'merdiff --help' for usage.");
    return 2;
}

if (launch.ShowHelp)
{
    Console.WriteLine(LaunchOptions.HelpText);
    return 0;
}

if (launch.ShowVersion)
{
    Console.WriteLine($"merdiff {version}");
    return 0;
}

// As a dotnet tool, MerDiff runs from wherever the user is, but its web assets and settings live
// next to the program, so the content root is the program's folder rather than the current folder.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = [.. launch.HostArgs],
    ContentRootPath = AppContext.BaseDirectory,
});

if (launch.RepositoryPath is not null)
{
    builder.Configuration[$"{MerDiffOptions.SectionName}:{nameof(MerDiffOptions.DefaultRepository)}"] = launch.RepositoryPath;
}

// Listen on 127.0.0.1 only, on a free port unless --port says otherwise. An explicit --urls or
// ASPNETCORE_URLS (as `dotnet run` uses in development) is respected when --port isn't given.
if (launch.PortSpecified || string.IsNullOrEmpty(builder.Configuration[WebHostDefaults.ServerUrlsKey]))
{
    builder.WebHost.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, launch.Port));
}

// Every launch gets a fresh key; development runs skip the check so `dotnet run` stays simple.
var token = LaunchToken.Create(required: !builder.Environment.IsDevelopment());
builder.Services.AddSingleton(token);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.Configure<MerDiffOptions>(builder.Configuration.GetSection(MerDiffOptions.SectionName));
builder.Services.AddScoped<MermaidInterop>();
builder.Services.AddSingleton(_ => new RecentRepositoryStore(
    builder.Configuration[$"{MerDiffOptions.SectionName}:{nameof(MerDiffOptions.RecentRepositoriesFile)}"] is { Length: > 0 } recentFile
        ? recentFile
        : RecentRepositoryStore.DefaultFilePath));
builder.Services.AddHttpClient(RemoteSourceFactory.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddSingleton<RemoteSourceFactory>();
builder.Services.AddScoped<RemoteCredentials>();
builder.Services.AddScoped<DiffCommands>();

var app = builder.Build();

app.UseMiddleware<LoopbackOnlyMiddleware>();
app.UseMiddleware<LaunchTokenMiddleware>();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Lifetime.ApplicationStarted.Register(() =>
{
    var addresses = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()?.Addresses ?? [];
    if (LaunchUrl.PickAddress(addresses) is not { } address)
    {
        return;
    }

    var url = LaunchUrl.Build(address, launch.RepositoryPath is null ? "" : "repo", token);
    Console.WriteLine();
    Console.WriteLine($"MerDiff {version} is running. Open this link to use it:");
    Console.WriteLine();
    Console.WriteLine($"    {url}");
    Console.WriteLine();
    Console.WriteLine("Press Ctrl+C to stop.");

    // In development, `dotnet run` opens the browser itself from launchSettings.json.
    if (launch.OpenBrowser && !app.Environment.IsDevelopment() && !BrowserLauncher.TryOpen(url))
    {
        Console.WriteLine("Couldn't open a browser automatically; open the link above yourself.");
    }
});

app.Run();
return 0;
