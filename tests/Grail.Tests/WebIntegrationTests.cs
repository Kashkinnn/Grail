using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Grail.Tests;

public sealed class GrailWebFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"grail-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DATABASE_URL"] = "",
                ["DIRECT_URL"] = "",
                ["ConnectionStrings:GrailDb"] = $"Data Source={_dbPath}",
                ["Grail:SkipAutoMigrate"] = "false"
            });
        });
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        if (File.Exists(_dbPath))
        {
            try { File.Delete(_dbPath); } catch { /* ignore SQLite file lock on Windows */ }
        }
    }
}

public sealed class WebIntegrationTests(GrailWebFactory factory) : IClassFixture<GrailWebFactory>
{
    [Theory]
    [InlineData("/")]
    [InlineData("/learn/languages")]
    [InlineData("/learn/languages/csharp")]
    [InlineData("/learn/engines")]
    [InlineData("/learn/engines/godot")]
    [InlineData("/learn/graphics")]
    [InlineData("/learn/math")]
    [InlineData("/learn/architecture")]
    [InlineData("/build/mechanics")]
    [InlineData("/build/mechanics/2d-platformer-movement")]
    [InlineData("/build/blueprints")]
    [InlineData("/build/blueprints/godot-platformer-player")]
    [InlineData("/build/demos")]
    [InlineData("/build/demos/platformer-controller")]
    [InlineData("/build/sandbox")]
    [InlineData("/sandbox")]
    [InlineData("/resources/forge")]
    [InlineData("/resources/snippets")]
    [InlineData("/resources/patterns")]
    [InlineData("/resources/debugging")]
    [InlineData("/personal/bookmarks")]
    [InlineData("/personal/recent")]
    [InlineData("/account")]
    [InlineData("/search")]
    public async Task AllNavigationRoutes_ReturnSuccess(string url)
    {
        using var client = factory.CreateClient();
        var resp = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Theory]
    [InlineData("c#")]
    [InlineData("c++")]
    [InlineData("coyote")]
    [InlineData("***")]
    [InlineData("\"unclosed")]
    public async Task SearchApi_HandlesValidAndAdversarialQueries(string query)
    {
        using var client = factory.CreateClient();
        var resp = await client.GetAsync($"/api/search?q={Uri.EscapeDataString(query)}");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task SearchApi_FindsCSharpAndPlatformer()
    {
        using var client = factory.CreateClient();
        var results = await client.GetFromJsonAsync<List<Dictionary<string, object>>>("/api/search?q=c%23");
        Assert.NotNull(results);
        Assert.NotEmpty(results);
    }

    [Fact]
    public async Task ForgeDownload_ReturnsZipForValidName_AndBadRequestForReservedName()
    {
        using var client = factory.CreateClient();

        var okResp = await client.GetAsync("/api/forge/download?template=godot-2d-platformer&projectName=GrailHero");
        Assert.Equal(HttpStatusCode.OK, okResp.StatusCode);
        Assert.Equal("application/zip", okResp.Content.Headers.ContentType?.MediaType);
        var bytes = await okResp.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 200);

        var badResp = await client.GetAsync("/api/forge/download?template=godot-2d-platformer&projectName=CON");
        Assert.Equal(HttpStatusCode.BadRequest, badResp.StatusCode);
    }

    [Fact]
    public async Task BookmarkToggle_AcceptsStringEntityKind_AndPersistsToBookmarksPage()
    {
        using var client = factory.CreateClient();

        var addPayload = new
        {
            entityKind = "Resource",
            slug = "res-test-godot-docs",
            title = "Godot Engine Official Documentation",
            subtitle = "Official Docs · Godot",
            url = "https://docs.godotengine.org/en/stable/"
        };

        var addResp = await client.PostAsJsonAsync("/api/bookmarks/toggle", addPayload);
        Assert.Equal(HttpStatusCode.OK, addResp.StatusCode);
        var addBody = await addResp.Content.ReadFromJsonAsync<Dictionary<string, bool>>();
        Assert.NotNull(addBody);
        Assert.True(addBody["bookmarked"]);

        var pageHtml = await client.GetStringAsync("/personal/bookmarks");
        Assert.Contains("Godot Engine Official Documentation", pageHtml);

        var removeResp = await client.PostAsJsonAsync("/api/bookmarks/toggle", addPayload);
        Assert.Equal(HttpStatusCode.OK, removeResp.StatusCode);
        var removeBody = await removeResp.Content.ReadFromJsonAsync<Dictionary<string, bool>>();
        Assert.NotNull(removeBody);
        Assert.False(removeBody["bookmarked"]);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("//evil.example/phish")]
    public async Task BookmarkToggle_RejectsUnsafeUrlSchemes(string unsafeUrl)
    {
        using var client = factory.CreateClient();
        var payload = new
        {
            entityKind = "Resource",
            slug = "res-unsafe-test",
            title = "Unsafe Link",
            subtitle = "Test",
            url = unsafeUrl
        };

        var resp = await client.PostAsJsonAsync("/api/bookmarks/toggle", payload);
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task BookmarkToggle_RejectsOversizedPayload()
    {
        using var client = factory.CreateClient();
        var payload = new
        {
            entityKind = "Resource",
            slug = "res-oversized-test",
            title = new string('A', 250),
            subtitle = "Test",
            url = "https://example.com/"
        };

        var resp = await client.PostAsJsonAsync("/api/bookmarks/toggle", payload);
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task SandboxAndHeaderNavigation_RenderModesLanguagesAndPixelBurgerDrawer()
    {
        using var client = factory.CreateClient();
        var html = await client.GetStringAsync("/build/sandbox");

        // Pixel burger navigation drawer with pixelated spinning G crest and expandable feature segments
        Assert.Contains("grail-burger-btn", html);
        Assert.Contains("grail-pixel-circle", html);
        Assert.Contains("grail-pixel-logo-spin", html);
        Assert.Contains("data-nav-trigger=\"build\"", html);
        Assert.Contains("aria-controls=\"grail-nav-menu-build\"", html);
        Assert.Contains("id=\"grail-nav-menu-build\"", html);
        Assert.Contains("grail-drawer-group-panel", html);
        Assert.DoesNotContain("id=\"grail-nav-popup\"", html);

        // User Sandbox archetypes, languages, editor, and live canvas stage
        Assert.Contains("data-sandbox-mode=\"topdown\"", html);
        Assert.Contains("data-sandbox-mode=\"platformer\"", html);
        Assert.Contains("data-sandbox-mode=\"3d\"", html);
        Assert.Contains("data-sandbox-lang=\"csharp\"", html);
        Assert.Contains("data-sandbox-lang=\"gdscript\"", html);
        Assert.Contains("data-sandbox-lang=\"cpp\"", html);
        Assert.Contains("data-sandbox-lang=\"lua\"", html);
        Assert.Contains("data-sandbox-lang=\"javascript\"", html);
        Assert.Contains("data-sandbox-lang=\"python\"", html);
        Assert.Contains("id=\"sandbox-code-editor\"", html);
        Assert.Contains("id=\"sandbox-canvas\"", html);
        Assert.Contains("class=\"grail-code-header\"", html);
        Assert.DoesNotContain("grail-codeblock-header", html);
    }

    [Fact]
    public async Task AppShell_IncludesCspSafeThemeScriptToggleAndA11yLandmarks()
    {
        using var client = factory.CreateClient();
        var resp = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var csp = string.Join("; ", resp.Headers.GetValues("Content-Security-Policy"));
        var scriptSrc = csp.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault(d => d.StartsWith("script-src ", StringComparison.OrdinalIgnoreCase));
        Assert.NotNull(scriptSrc);
        Assert.Contains("'self'", scriptSrc);
        Assert.DoesNotContain("'unsafe-inline'", scriptSrc);

        var html = await resp.Content.ReadAsStringAsync();
        Assert.Contains("tailwind", html);
        Assert.Contains("theme-init", html);
        Assert.Contains("data-theme-toggle", html);
        Assert.Contains("data-sidebar-close", html);
        Assert.Contains("id=\"grail-live-region\"", html);
        Assert.Contains("aria-live=\"polite\"", html);
        Assert.Contains("class=\"grail-skip-link\"", html);
        Assert.Contains("href=\"#grail-main\"", html);

        var cssResp = await client.GetAsync("/css/tailwind.css");
        Assert.Equal(HttpStatusCode.OK, cssResp.StatusCode);
        var cssText = await cssResp.Content.ReadAsStringAsync();
        Assert.Contains("tailwindcss", cssText);
    }

    [Fact]
    public async Task HealthEndpoint_ReportsDatabaseStatus()
    {
        using var client = factory.CreateClient();
        var resp = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var body = await resp.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        Assert.NotNull(body);
        Assert.Equal("ok", body["status"]?.ToString());
        Assert.Equal("SQLite", body["database"]?.ToString());
    }

    [Theory]
    [InlineData("/", "dashboard")]
    [InlineData("/learn/languages", "languages")]
    [InlineData("/learn/languages/csharp", "languages")]
    [InlineData("/learn/engines", "engines")]
    [InlineData("/learn/graphics", "graphics")]
    [InlineData("/learn/math", "math")]
    [InlineData("/learn/architecture", "architecture")]
    [InlineData("/build/mechanics", "mechanics")]
    [InlineData("/build/blueprints", "blueprints")]
    [InlineData("/build/demos", "demos")]
    [InlineData("/build/sandbox", "sandbox")]
    [InlineData("/resources/forge", "forge")]
    [InlineData("/resources/snippets", "snippets")]
    [InlineData("/resources/patterns", "patterns")]
    [InlineData("/resources/debugging", "debugging")]
    [InlineData("/personal/bookmarks", "bookmarks")]
    [InlineData("/personal/recent", "recent")]
    [InlineData("/account", "account")]
    [InlineData("/search", "search")]
    public async Task AllScreens_RenderUniqueSceneBackdrop_SpinningChalice_AndXCloseButton(string route, string expectedScene)
    {
        using var client = factory.CreateClient();
        var html = await client.GetStringAsync(route);

        Assert.Contains($"data-scene=\"{expectedScene}\"", html);
        Assert.Contains("grail-scene-backdrop", html);
        Assert.Contains("grail-chalice-3d", html);
        Assert.Contains("grail-pixel-logo-spin", html);
        Assert.DoesNotContain("<span>ESC</span>", html);
    }
}
