using System.Net;
using MerDiff.Web.Components;
using MerDiff.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// `merdiff <path>` (or `dotnet run -- <path>`): a bare first argument is the repository Local Repo mode opens.
if (args is [var first, ..] && !first.StartsWith('-') && !first.Contains('='))
{
    builder.Configuration[$"{MerDiffOptions.SectionName}:{nameof(MerDiffOptions.DefaultRepository)}"] = first;
}

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.Configure<MerDiffOptions>(builder.Configuration.GetSection(MerDiffOptions.SectionName));
builder.Services.AddScoped<MermaidInterop>();
builder.Services.AddSingleton(_ => new RecentRepositoryStore(RecentRepositoryStore.DefaultFilePath));
builder.Services.AddHttpClient(RemoteSourceFactory.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddSingleton<RemoteSourceFactory>();
builder.Services.AddScoped<RemoteCredentials>();
builder.Services.AddScoped<DiffCommands>();

var app = builder.Build();

// MerDiff reads files and repositories on this machine, so only this machine may use it.
app.Use(async (context, next) =>
{
    var remote = context.Connection.RemoteIpAddress;
    if (remote is not null && !IPAddress.IsLoopback(remote.IsIPv4MappedToIPv6 ? remote.MapToIPv4() : remote))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }

    await next(context);
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
