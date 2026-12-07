using System.Security.Claims;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Grail.Application.Models;
using Grail.Application.Services;
using Grail.Core.Entities;
using Grail.Core.Enums;
using Grail.Core.Interfaces;
using Grail.Infrastructure;
using Grail.Infrastructure.Persistence;
using Grail.Infrastructure.Persistence.Seed;
using Grail.Web.Components;
using Grail.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

var portEnv = Environment.GetEnvironmentVariable("PORT");
var urlsEnv = Environment.GetEnvironmentVariable("ASPNETCORE_URLS");
if (!string.IsNullOrWhiteSpace(portEnv) &&
    string.IsNullOrWhiteSpace(urlsEnv) &&
    int.TryParse(portEnv, out var port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

builder.Services.AddGrailInfrastructure(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "grail.auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
        options.LoginPath = "/account";
    });
builder.Services.AddAuthorization();
builder.Services.AddScoped<IGrailUserContext, GrailWebUserContext>();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options =>
    {
        options.DetailedErrors = builder.Environment.IsDevelopment();
    });

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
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
    options.AddPolicy("auth-write", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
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

var disableHttpsRedirect = app.Configuration.GetValue<bool>("Grail:DisableHttpsRedirection") ||
                           !string.IsNullOrWhiteSpace(portEnv);
if (!disableHttpsRedirect)
{
    app.UseHttpsRedirection();
}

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
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapStaticAssets();

// ================= MINIMAL APIs =================
app.MapGet("/api/health", async (
    GrailDbContext db,
    IGrailDatabaseInfo dbInfo,
    ISupabaseAuthService auth,
    CancellationToken ct) =>
{
    var canConnect = await db.Database.CanConnectAsync(ct);
    var payload = new
    {
        status = canConnect ? "ok" : "degraded",
        app = "THE GRAIL",
        database = dbInfo.ProviderDisplayName,
        supabaseAuthConfigured = auth.IsConfigured
    };

    return canConnect
        ? Results.Ok(payload)
        : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
});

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

    if (!GrailUrlValidator.IsSafeUrl(url))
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

app.MapPost("/api/auth/login", async (
    AuthFormModel req,
    ISupabaseAuthService auth,
    HttpContext httpContext,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Password))
        return Results.BadRequest(new { error = "Email and password are required." });

    var result = await auth.SignInAsync(req.Email, req.Password, ct);
    if (!result.Success || string.IsNullOrWhiteSpace(result.UserId))
        return Results.BadRequest(new { error = result.ErrorMessage ?? "Sign-in failed." });

    await SignInCookieAsync(httpContext, result.UserId, result.Email ?? req.Email.Trim(), result.AccessToken);
    return Results.Ok(new { success = true, userId = result.UserId, email = result.Email });
}).RequireRateLimiting("auth-write");

app.MapPost("/api/auth/signup", async (
    AuthFormModel req,
    ISupabaseAuthService auth,
    HttpContext httpContext,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Password) || req.Password.Length < 6)
        return Results.BadRequest(new { error = "Provide a valid email and a password of at least 6 characters." });

    var result = await auth.SignUpAsync(req.Email, req.Password, ct);
    if (!result.Success)
        return Results.BadRequest(new { error = result.ErrorMessage ?? "Registration failed." });

    if (!result.RequiresEmailConfirmation && !string.IsNullOrWhiteSpace(result.UserId))
    {
        await SignInCookieAsync(httpContext, result.UserId, result.Email ?? req.Email.Trim(), result.AccessToken);
    }

    return Results.Ok(new
    {
        success = true,
        requiresEmailConfirmation = result.RequiresEmailConfirmation,
        email = result.Email
    });
}).RequireRateLimiting("auth-write");

app.MapPost("/api/auth/logout", async (
    ISupabaseAuthService auth,
    HttpContext httpContext,
    CancellationToken ct) =>
{
    var token = httpContext.User.FindFirstValue("grail:access_token");
    await auth.SignOutAsync(token, ct);
    await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Ok(new { success = true });
}).RequireRateLimiting("auth-write");

static async Task SignInCookieAsync(HttpContext httpContext, string userId, string email, string? accessToken)
{
    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, userId),
        new(ClaimTypes.Email, email),
        new(ClaimTypes.Name, email)
    };
    if (!string.IsNullOrWhiteSpace(accessToken))
    {
        claims.Add(new Claim("grail:access_token", accessToken));
    }

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    var principal = new ClaimsPrincipal(identity);
    await httpContext.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        principal,
        new AuthenticationProperties { IsPersistent = true });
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
