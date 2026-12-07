using Grail.Application.Services;
using Grail.Core.Entities;
using Grail.Core.Enums;
using Grail.Core.Interfaces;
using Grail.Infrastructure.Persistence;
using Grail.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Grail.Tests;

public sealed class CrudAndSecurityTests
{
    private sealed class FixedUserContext(GrailUserInfo user) : IGrailUserContext
    {
        public GrailUserInfo Current { get; set; } = user;
        public Task<GrailUserInfo> GetCurrentUserAsync(CancellationToken ct = default) => Task.FromResult(Current);
    }

    private static async Task<(SqliteConnection Conn, GrailDbContext Db)> CreateInMemoryDbAsync()
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var options = new DbContextOptionsBuilder<GrailDbContext>()
            .UseSqlite(conn)
            .Options;
        var db = new GrailDbContext(options);
        await db.Database.EnsureCreatedAsync();
        return (conn, db);
    }

    [Fact]
    public async Task PersonalizationRepository_SupportsFullCollectionAndBookmarkCrud_AndOwnerIsolation()
    {
        var (conn, db) = await CreateInMemoryDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var userCtx = new FixedUserContext(new GrailUserInfo("user-alpha", "alpha@example.com", true));
        var repo = new PersonalizationRepository(db, userCtx);

        // Create collection
        var col = await repo.CreateCollectionAsync(new BookmarkCollection
        {
            Name = "Physics References",
            Description = "Platformer & collision math",
            ColorTag = "gold"
        });
        Assert.True(col.Id > 0);

        // Create bookmark inside collection
        var bm = await repo.CreateBookmarkAsync(new Bookmark
        {
            Title = "Coyote Time Guide",
            Url = "/build/mechanics/2d-platformer-movement",
            EntityKind = EntityKind.Mechanic,
            Subtitle = "2D Platformer Movement",
            Notes = "Use 0.12s coyote window",
            CollectionId = col.Id
        });
        Assert.Equal(col.Id, bm.CollectionId);

        // Read back with collection navigation
        var loaded = await repo.GetBookmarkByIdAsync(bm.Id);
        Assert.NotNull(loaded);
        Assert.Equal("Physics References", loaded.Collection?.Name);

        // Update bookmark
        var updated = await repo.UpdateBookmarkAsync(new Bookmark
        {
            Id = bm.Id,
            Title = "Coyote Time & Jump Buffer",
            Url = "/build/mechanics/2d-platformer-movement",
            EntityKind = EntityKind.Mechanic,
            Subtitle = "Updated subtitle",
            Notes = "0.10s coyote + 0.12s buffer",
            CollectionId = col.Id
        });
        Assert.NotNull(updated);
        Assert.Equal("Coyote Time & Jump Buffer", updated.Title);

        // Owner isolation: different user sees empty workspace and cannot delete/update user-alpha's items
        userCtx.Current = new GrailUserInfo("user-beta", "beta@example.com", true);
        Assert.Empty(await repo.GetBookmarksAsync());
        Assert.Empty(await repo.GetCollectionsAsync());
        Assert.False(await repo.DeleteCollectionAsync(col.Id));

        // Switch back to user-alpha and delete collection -> bookmark remains Uncategorized
        userCtx.Current = new GrailUserInfo("user-alpha", "alpha@example.com", true);
        Assert.True(await repo.DeleteCollectionAsync(col.Id));
        var afterColDelete = await repo.GetBookmarkByIdAsync(bm.Id);
        Assert.NotNull(afterColDelete);
        Assert.Null(afterColDelete.CollectionId);

        // Delete bookmark
        await repo.RemoveBookmarkAsync(bm.Id);
        Assert.Null(await repo.GetBookmarkByIdAsync(bm.Id));
    }

    [Fact]
    public async Task PersonalizationRepository_RejectsUnsafeUrls()
    {
        var (conn, db) = await CreateInMemoryDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var repo = new PersonalizationRepository(db);

        await Assert.ThrowsAsync<ArgumentException>(() => repo.CreateBookmarkAsync(new Bookmark
        {
            Title = "Bad Link",
            Url = "javascript:alert(1)",
            EntityKind = EntityKind.Resource
        }));

        Assert.False(GrailUrlValidator.IsSafeUrl("//evil.example/phish"));
        Assert.True(GrailUrlValidator.IsSafeUrl("/build/sandbox"));
        Assert.True(GrailUrlValidator.IsSafeUrl("https://docs.godotengine.org/"));
    }

    [Fact]
    public async Task SnippetRepository_SupportsCustomSnippetCrud_AndProtectsSeededSnippets()
    {
        var (conn, db) = await CreateInMemoryDbAsync();
        await using var _ = conn;
        await using var __ = db;

        // Seeded system snippet
        var seeded = new CodeSnippet
        {
            Slug = "seeded-helper",
            Title = "Seeded Fixed Timestep",
            Category = "Architecture",
            Engine = EngineKind.EngineAgnostic,
            Language = LanguageKind.CSharp,
            FileName = "FixedStep.cs",
            Description = "System snippet",
            CodeRaw = "public class FixedStep {}",
            IsUserCreated = false,
            OwnerKey = "system"
        };
        db.CodeSnippets.Add(seeded);
        await db.SaveChangesAsync();

        var userCtx = new FixedUserContext(new GrailUserInfo("user-1", "u1@example.com", true));
        var repo = new SnippetRepository(db, userCtx);

        // Seeded snippet cannot be modified or deleted via user CRUD
        Assert.Null(await repo.UpdateAsync(new CodeSnippet
        {
            Id = seeded.Id,
            Title = "Hacked",
            Description = "Should fail",
            CodeRaw = "nope"
        }));
        Assert.False(await repo.DeleteAsync(seeded.Id));

        // Create custom snippet
        var created = await repo.CreateAsync(new CodeSnippet
        {
            Title = "Frame Independent Lerp",
            Category = "Math",
            Engine = EngineKind.Godot,
            Language = LanguageKind.GDScript,
            FileName = "exp_decay.gd",
            Description = "Exponential smoothing helper",
            CodeRaw = "func exp_decay(a: float, b: float, decay: float, dt: float) -> float:\n\treturn b + (a - b) * exp(-decay * dt)"
        });
        Assert.True(created.IsUserCreated);
        Assert.Equal("user-1", created.OwnerKey);
        Assert.StartsWith("custom-", created.Slug);

        // Update custom snippet
        var updated = await repo.UpdateAsync(new CodeSnippet
        {
            Id = created.Id,
            Title = "Exponential Decay Lerp",
            Category = "Math",
            Engine = EngineKind.Godot,
            Language = LanguageKind.GDScript,
            FileName = "exp_decay.gd",
            Description = "Updated exponential smoothing helper",
            CodeRaw = created.CodeRaw
        });
        Assert.NotNull(updated);
        Assert.Equal("Exponential Decay Lerp", updated.Title);

        // Other user cannot see or delete user-1's custom snippet
        userCtx.Current = new GrailUserInfo("user-2", "u2@example.com", true);
        Assert.False(await repo.DeleteAsync(created.Id));
        var user2Visible = await repo.GetAllAsync();
        Assert.DoesNotContain(user2Visible, s => s.Id == created.Id);

        // Owner deletes custom snippet
        userCtx.Current = new GrailUserInfo("user-1", "u1@example.com", true);
        Assert.True(await repo.DeleteAsync(created.Id));
        Assert.Null(await repo.GetByIdAsync(created.Id));
    }
}
