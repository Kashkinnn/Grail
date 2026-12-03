using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Grail.Core.Entities;
using Grail.Core.Enums;
using Grail.Core.Interfaces;
using Grail.Infrastructure;
using Grail.Infrastructure.Persistence.Seed;
using Grail.Web.Components;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrailInfrastructure(builder.Configuration);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("forge-download", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
    options.AddPolicy("bookmarks-write", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Configuration.GetValue<bool>("Grail:SkipAutoMigrate"))
{
    await GrailDbInitializer.InitializeAsync(app.Services);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

// Security & CSP Headers
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "DENY";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    headers["Content-Security-Policy"] =
        "default-src 'self'; " +
        "script-src 'self'; " +
        "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; " +
        "font-src 'self' https://fonts.gstatic.com; " +
        "img-src 'self' data:; " +
        "connect-src 'self' ws: wss:; " +
        "object-src 'none'; " +
        "base-uri 'self'; " +
        "frame-ancestors 'none';";
    await next();
});

app.UseRateLimiter();
app.UseAntiforgery();
app.MapStaticAssets();

// ================= MINIMAL APIs =================
app.MapGet("/api/health", () => Results.Ok(new { status = "ok", app = "THE GRAIL" }));

app.MapGet("/api/search", async (
    string? q,
    string? kind,
    string? engine,
    string? language,
    string? difficulty,
    string? category,
    int? limit,
    ISearchService search,
    CancellationToken ct) =>
{
    EntityKind? parsedKind = Enum.TryParse<EntityKind>(kind, true, out var k) ? k : null;
    EngineKind? parsedEngine = Enum.TryParse<EngineKind>(engine, true, out var e) ? e : null;
    LanguageKind? parsedLang = Enum.TryParse<LanguageKind>(language, true, out var l) ? l : null;
    DifficultyLevel? parsedDiff = Enum.TryParse<DifficultyLevel>(difficulty, true, out var d) ? d : null;

    var results = await search.SearchAsync(
        new SearchQuery(q ?? "", parsedKind, parsedEngine, parsedLang, parsedDiff, category, limit ?? 30), ct);
    return Results.Ok(results);
});

app.MapGet("/api/search/suggestions", async (string? q, ISearchService search, CancellationToken ct) =>
{
    var suggestions = await search.GetSuggestionsAsync(q ?? "", ct);
    return Results.Ok(suggestions);
});

app.MapGet("/api/forge/download", async (
    string? template,
    string? projectName,
    IForgeService forge,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(template))
        return Results.BadRequest(new { error = "Template slug is required." });

    var result = await forge.BuildArchiveAsync(template, projectName ?? "GrailProject", ct);
    if (!result.Success)
        return Results.BadRequest(new { error = result.ErrorMessage });

    return Results.File(result.Content, "application/zip", result.FileName);
}).RequireRateLimiting("forge-download");

app.MapPost("/api/bookmarks/toggle", async (
    BookmarkRequest req,
    IPersonalizationRepository repo,
    CancellationToken ct) =>
{
    var slug = req.Slug?.Trim() ?? "";
    var title = req.Title?.Trim() ?? "";
    var subtitle = req.Subtitle?.Trim() ?? "";
    var url = req.Url?.Trim() ?? "";

    if (!Enum.IsDefined(req.EntityKind) || string.IsNullOrWhiteSpace(slug) || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(url))
        return Results.BadRequest(new { error = "Invalid bookmark payload." });

    if (slug.Length > 120 || title.Length > 200 || subtitle.Length > 300 || url.Length > 500)
        return Results.BadRequest(new { error = "Bookmark field exceeds maximum allowed length." });

    if (!IsSafeBookmarkUrl(url))
        return Results.BadRequest(new { error = "Bookmark URL must be a relative path or an http/https URL." });

    var bookmarked = await repo.ToggleBookmarkAsync(new Bookmark
    {
        EntityKind = req.EntityKind,
        Slug = slug,
        Title = title,
        Subtitle = subtitle,
        Url = url
    }, ct);

    return Results.Ok(new { bookmarked });
}).RequireRateLimiting("bookmarks-write");

static bool IsSafeBookmarkUrl(string url)
{
    if (url.StartsWith('/') && !url.StartsWith("//"))
        return true;

    return Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
           (uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase) ||
            uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase));
}

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public sealed record BookmarkRequest(
    [property: JsonConverter(typeof(JsonStringEnumConverter))] EntityKind EntityKind,
    string Slug,
    string Title,
    string? Subtitle,
    string Url);

public partial class Program { }
