using Grail.Application.Models;
using Grail.Application.Services;
using Grail.Core.Entities;
using Grail.Core.Enums;
using Grail.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Grail.Infrastructure.Persistence.Repositories;

public sealed class CodexRepository(IDbContextFactory<GrailDbContext> dbFactory) : ICodexRepository
{
    public async Task<IReadOnlyList<CodexArticle>> GetByCategoryAsync(CodexCategory category, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.CodexArticles.AsNoTracking()
            .Where(x => x.Category == category)
            .OrderBy(x => x.Title)
            .ToListAsync(ct);
    }

    public async Task<CodexArticle?> GetBySlugAsync(CodexCategory category, string slug, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.CodexArticles.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Category == category && x.Slug == slug, ct);
    }

    public async Task<CodexArticle?> GetAnyBySlugAsync(string slug, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.CodexArticles.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Slug == slug, ct);
    }

    public async Task<IReadOnlyList<CodexArticle>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.CodexArticles.AsNoTracking()
            .OrderBy(x => x.Category)
            .ThenBy(x => x.Title)
            .ToListAsync(ct);
    }
}

public sealed class MechanicRepository(IDbContextFactory<GrailDbContext> dbFactory) : IMechanicRepository
{
    public async Task<IReadOnlyList<Mechanic>> GetAllAsync(
        string? category = null,
        EngineKind? engine = null,
        LanguageKind? language = null,
        DifficultyLevel? difficulty = null,
        CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var query = db.Mechanics.AsNoTracking().Include(x => x.Implementations).AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(x => x.Category == category);

        if (difficulty.HasValue)
            query = query.Where(x => x.Difficulty == difficulty.Value);

        if (engine.HasValue)
            query = query.Where(x => x.Implementations.Any(i => i.Engine == engine.Value));

        if (language.HasValue)
            query = query.Where(x => x.Implementations.Any(i => i.Language == language.Value));

        return await query.OrderBy(x => x.Id).ToListAsync(ct);
    }

    public async Task<Mechanic?> GetBySlugAsync(string slug, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Mechanics.AsNoTracking()
            .Include(x => x.Implementations)
            .FirstOrDefaultAsync(x => x.Slug == slug, ct);
    }
}

public sealed class BlueprintRepository(IDbContextFactory<GrailDbContext> dbFactory) : IBlueprintRepository
{
    public async Task<IReadOnlyList<SceneBlueprint>> GetAllAsync(EngineKind? engine = null, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var query = db.SceneBlueprints.AsNoTracking().AsQueryable();
        if (engine.HasValue)
            query = query.Where(x => x.Engine == engine.Value);
        return await query.OrderBy(x => x.Title).ToListAsync(ct);
    }

    public async Task<SceneBlueprint?> GetBySlugAsync(string slug, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.SceneBlueprints.AsNoTracking().FirstOrDefaultAsync(x => x.Slug == slug, ct);
    }
}

public sealed class DemonstrationRepository(IDbContextFactory<GrailDbContext> dbFactory) : IDemonstrationRepository
{
    public async Task<IReadOnlyList<Demonstration>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Demonstrations.AsNoTracking().OrderBy(x => x.SortOrder).ToListAsync(ct);
    }

    public async Task<Demonstration?> GetBySlugAsync(string slug, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Demonstrations.AsNoTracking().FirstOrDefaultAsync(x => x.Slug == slug, ct);
    }
}

public sealed class ProjectTemplateRepository(IDbContextFactory<GrailDbContext> dbFactory) : IProjectTemplateRepository
{
    public async Task<IReadOnlyList<ProjectTemplate>> GetAllAsync(EngineKind? engine = null, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var query = db.ProjectTemplates.AsNoTracking().AsQueryable();
        if (engine.HasValue)
            query = query.Where(x => x.Engine == engine.Value);
        return await query.OrderBy(x => x.Id).ToListAsync(ct);
    }

    public async Task<ProjectTemplate?> GetBySlugAsync(string slug, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.ProjectTemplates.AsNoTracking().FirstOrDefaultAsync(x => x.Slug == slug, ct);
    }
}

public sealed class SnippetRepository : ISnippetRepository
{
    private readonly IDbContextFactory<GrailDbContext>? _dbFactory;
    private readonly GrailDbContext? _testDb;
    private readonly IGrailUserContext? _userContext;

    [ActivatorUtilitiesConstructor]
    public SnippetRepository(IDbContextFactory<GrailDbContext> dbFactory, IGrailUserContext? userContext = null)
    {
        _dbFactory = dbFactory;
        _userContext = userContext;
    }

    public SnippetRepository(GrailDbContext db, IGrailUserContext? userContext = null)
    {
        _testDb = db;
        _userContext = userContext;
    }

    public async Task<IReadOnlyList<CodeSnippet>> GetAllAsync(EngineKind? engine = null, LanguageKind? language = null, CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        return await WithDbAsync(async db =>
        {
            var query = db.CodeSnippets.AsNoTracking()
                .Where(x => !x.IsUserCreated || x.OwnerKey == user.OwnerKey);

            if (engine.HasValue)
                query = query.Where(x => x.Engine == engine.Value);
            if (language.HasValue)
                query = query.Where(x => x.Language == language.Value);

            return (IReadOnlyList<CodeSnippet>)await query
                .OrderByDescending(x => x.IsUserCreated)
                .ThenBy(x => x.Title)
                .ToListAsync(ct);
        }, ct);
    }

    public async Task<CodeSnippet?> GetBySlugAsync(string slug, CancellationToken ct = default)
        => await WithDbAsync(db => db.CodeSnippets.AsNoTracking().FirstOrDefaultAsync(x => x.Slug == slug, ct), ct);

    public async Task<CodeSnippet?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        return await WithDbAsync(db => db.CodeSnippets.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && (!x.IsUserCreated || x.OwnerKey == user.OwnerKey), ct), ct);
    }

    public async Task<CodeSnippet> CreateAsync(CodeSnippet snippet, CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        var now = DateTime.UtcNow;

        return await WithDbAsync(async db =>
        {
            snippet.Title = snippet.Title.Trim();
            snippet.Category = string.IsNullOrWhiteSpace(snippet.Category) ? "Gameplay Utility" : snippet.Category.Trim();
            snippet.EngineVersion = snippet.EngineVersion?.Trim() ?? string.Empty;
            snippet.FileName = string.IsNullOrWhiteSpace(snippet.FileName) ? "snippet.txt" : snippet.FileName.Trim();
            snippet.SetupNotes = snippet.SetupNotes?.Trim() ?? string.Empty;
            snippet.Description = snippet.Description.Trim();
            snippet.CodeRaw = snippet.CodeRaw.TrimEnd();
            snippet.TagsCsv = snippet.TagsCsv?.Trim() ?? string.Empty;
            snippet.IsUserCreated = true;
            snippet.OwnerKey = user.OwnerKey;
            snippet.CreatedUtc = now;
            snippet.UpdatedUtc = now;
            snippet.Slug = await GenerateUniqueSlugAsync(db, snippet.Title, ct);

            db.CodeSnippets.Add(snippet);
            await db.SaveChangesAsync(ct);
            return snippet;
        }, ct);
    }

    public async Task<CodeSnippet?> UpdateAsync(CodeSnippet snippet, CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        return await WithDbAsync(async db =>
        {
            var existing = await db.CodeSnippets.FirstOrDefaultAsync(
                x => x.Id == snippet.Id && x.IsUserCreated && x.OwnerKey == user.OwnerKey, ct);

            if (existing is null)
                return null;

            existing.Title = snippet.Title.Trim();
            existing.Category = string.IsNullOrWhiteSpace(snippet.Category) ? "Gameplay Utility" : snippet.Category.Trim();
            existing.Engine = snippet.Engine;
            existing.Language = snippet.Language;
            existing.EngineVersion = snippet.EngineVersion?.Trim() ?? string.Empty;
            existing.FileName = string.IsNullOrWhiteSpace(snippet.FileName) ? "snippet.txt" : snippet.FileName.Trim();
            existing.SetupNotes = snippet.SetupNotes?.Trim() ?? string.Empty;
            existing.Description = snippet.Description.Trim();
            existing.CodeRaw = snippet.CodeRaw.TrimEnd();
            existing.TagsCsv = snippet.TagsCsv?.Trim() ?? string.Empty;
            existing.UpdatedUtc = DateTime.UtcNow;

            await db.SaveChangesAsync(ct);
            return existing;
        }, ct);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        return await WithDbAsync(async db =>
        {
            var existing = await db.CodeSnippets.FirstOrDefaultAsync(
                x => x.Id == id && x.IsUserCreated && x.OwnerKey == user.OwnerKey, ct);

            if (existing is null)
                return false;

            db.CodeSnippets.Remove(existing);
            await db.SaveChangesAsync(ct);
            return true;
        }, ct);
    }

    private async Task<T> WithDbAsync<T>(Func<GrailDbContext, Task<T>> action, CancellationToken ct)
    {
        if (_dbFactory is not null)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            return await action(db);
        }

        return await action(_testDb!);
    }

    private async Task<GrailUserInfo> GetUserAsync(CancellationToken ct)
        => _userContext is not null ? await _userContext.GetCurrentUserAsync(ct) : GrailUserInfo.Guest;

    private static async Task<string> GenerateUniqueSlugAsync(GrailDbContext db, string title, CancellationToken ct)
    {
        var baseSlug = Slugify(title);
        var candidate = $"custom-{baseSlug}";
        var suffix = 2;

        while (await db.CodeSnippets.AsNoTracking().AnyAsync(x => x.Slug == candidate, ct))
        {
            candidate = $"custom-{baseSlug}-{suffix}";
            suffix++;
        }

        return candidate;
    }

    private static string Slugify(string value)
    {
        var chars = value.ToLowerInvariant()
            .Select(c => char.IsLetterOrDigit(c) ? c : '-')
            .ToArray();
        var collapsed = string.Join('-', new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
        if (string.IsNullOrWhiteSpace(collapsed))
            return "snippet";
        return collapsed.Length > 72 ? collapsed[..72].TrimEnd('-') : collapsed;
    }
}

public sealed class PersonalizationRepository : IPersonalizationRepository
{
    private readonly IDbContextFactory<GrailDbContext>? _dbFactory;
    private readonly GrailDbContext? _testDb;
    private readonly IGrailUserContext? _userContext;
    private readonly SemaphoreSlim _bookmarkCacheGate = new(1, 1);
    private readonly Dictionary<string, HashSet<(EntityKind Kind, string Slug)>> _bookmarkedByOwner = new(StringComparer.Ordinal);

    [ActivatorUtilitiesConstructor]
    public PersonalizationRepository(IDbContextFactory<GrailDbContext> dbFactory, IGrailUserContext? userContext = null)
    {
        _dbFactory = dbFactory;
        _userContext = userContext;
    }

    public PersonalizationRepository(GrailDbContext db, IGrailUserContext? userContext = null)
    {
        _testDb = db;
        _userContext = userContext;
    }

    public async Task<IReadOnlyList<Bookmark>> GetBookmarksAsync(CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        return await WithDbAsync(async db => (IReadOnlyList<Bookmark>)await db.Bookmarks.AsNoTracking()
            .Include(x => x.Collection)
            .Where(x => x.OwnerKey == user.OwnerKey)
            .OrderByDescending(x => x.UpdatedUtc)
            .ThenByDescending(x => x.CreatedUtc)
            .ToListAsync(ct), ct);
    }

    public async Task<Bookmark?> GetBookmarkByIdAsync(int id, CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        return await WithDbAsync(db => db.Bookmarks.AsNoTracking()
            .Include(x => x.Collection)
            .FirstOrDefaultAsync(x => x.Id == id && x.OwnerKey == user.OwnerKey, ct), ct);
    }

    public async Task<bool> IsBookmarkedAsync(EntityKind kind, string slug, CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        await _bookmarkCacheGate.WaitAsync(ct);
        try
        {
            if (!_bookmarkedByOwner.TryGetValue(user.OwnerKey, out var set))
            {
                var pairs = await WithDbAsync(db => db.Bookmarks.AsNoTracking()
                    .Where(x => x.OwnerKey == user.OwnerKey)
                    .Select(x => new { x.EntityKind, x.Slug })
                    .ToListAsync(ct), ct);

                set = pairs.Select(p => (p.EntityKind, p.Slug)).ToHashSet();
                _bookmarkedByOwner[user.OwnerKey] = set;
            }

            return set.Contains((kind, slug));
        }
        finally
        {
            _bookmarkCacheGate.Release();
        }
    }

    public async Task<bool> ToggleBookmarkAsync(Bookmark bookmark, CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        var result = await WithDbAsync(async db =>
        {
            var existing = await db.Bookmarks.FirstOrDefaultAsync(
                x => x.OwnerKey == user.OwnerKey && x.EntityKind == bookmark.EntityKind && x.Slug == bookmark.Slug, ct);

            if (existing is not null)
            {
                db.Bookmarks.Remove(existing);
                await db.SaveChangesAsync(ct);
                return false;
            }

            var now = DateTime.UtcNow;
            bookmark.OwnerKey = user.OwnerKey;
            bookmark.CreatedUtc = now;
            bookmark.UpdatedUtc = now;
            bookmark.Notes ??= string.Empty;
            db.Bookmarks.Add(bookmark);
            try
            {
                await db.SaveChangesAsync(ct);
                return true;
            }
            catch (DbUpdateException)
            {
                db.Entry(bookmark).State = EntityState.Detached;
                return await db.Bookmarks.AsNoTracking().AnyAsync(
                    x => x.OwnerKey == user.OwnerKey && x.EntityKind == bookmark.EntityKind && x.Slug == bookmark.Slug, ct);
            }
        }, ct);

        await InvalidateBookmarkCacheAsync(user.OwnerKey, ct);
        return result;
    }

    public async Task<Bookmark> CreateBookmarkAsync(Bookmark bookmark, CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        var title = bookmark.Title?.Trim() ?? string.Empty;
        var url = bookmark.Url?.Trim() ?? string.Empty;
        var subtitle = bookmark.Subtitle?.Trim() ?? string.Empty;
        var notes = bookmark.Notes?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(title) || !GrailUrlValidator.IsSafeUrl(url))
            throw new ArgumentException("Bookmark requires a valid title and safe URL.");

        var created = await WithDbAsync(async db =>
        {
            var slug = string.IsNullOrWhiteSpace(bookmark.Slug)
                ? await GenerateUniqueBookmarkSlugAsync(db, user.OwnerKey, bookmark.EntityKind, title, ct)
                : bookmark.Slug.Trim();

            int? validCollectionId = await ValidateOwnedCollectionIdAsync(db, user.OwnerKey, bookmark.CollectionId, ct);

            var existing = await db.Bookmarks.FirstOrDefaultAsync(
                x => x.OwnerKey == user.OwnerKey && x.EntityKind == bookmark.EntityKind && x.Slug == slug, ct);

            var now = DateTime.UtcNow;
            if (existing is not null)
            {
                existing.Title = title;
                existing.Subtitle = subtitle;
                existing.Url = url;
                existing.Notes = notes;
                existing.CollectionId = validCollectionId;
                existing.UpdatedUtc = now;
                await db.SaveChangesAsync(ct);
                return existing;
            }

            var entity = new Bookmark
            {
                EntityKind = bookmark.EntityKind,
                Slug = slug,
                Title = title,
                Subtitle = subtitle,
                Url = url,
                Notes = notes,
                CollectionId = validCollectionId,
                OwnerKey = user.OwnerKey,
                CreatedUtc = now,
                UpdatedUtc = now
            };

            db.Bookmarks.Add(entity);
            await db.SaveChangesAsync(ct);
            return entity;
        }, ct);

        await InvalidateBookmarkCacheAsync(user.OwnerKey, ct);
        return created;
    }

    public async Task<Bookmark?> UpdateBookmarkAsync(Bookmark bookmark, CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        var title = bookmark.Title?.Trim() ?? string.Empty;
        var url = bookmark.Url?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(title) || !GrailUrlValidator.IsSafeUrl(url))
            throw new ArgumentException("Bookmark requires a valid title and safe URL.");

        var updated = await WithDbAsync(async db =>
        {
            var existing = await db.Bookmarks.FirstOrDefaultAsync(
                x => x.Id == bookmark.Id && x.OwnerKey == user.OwnerKey, ct);

            if (existing is null)
                return null;

            existing.Title = title;
            existing.Subtitle = bookmark.Subtitle?.Trim() ?? string.Empty;
            existing.Url = url;
            existing.Notes = bookmark.Notes?.Trim() ?? string.Empty;
            existing.EntityKind = bookmark.EntityKind;
            existing.CollectionId = await ValidateOwnedCollectionIdAsync(db, user.OwnerKey, bookmark.CollectionId, ct);
            existing.UpdatedUtc = DateTime.UtcNow;

            await db.SaveChangesAsync(ct);
            return existing;
        }, ct);

        await InvalidateBookmarkCacheAsync(user.OwnerKey, ct);
        return updated;
    }

    public async Task RemoveBookmarkAsync(int id, CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        await WithDbAsync(async db =>
        {
            var existing = await db.Bookmarks.FirstOrDefaultAsync(
                x => x.Id == id && x.OwnerKey == user.OwnerKey, ct);
            if (existing is not null)
            {
                db.Bookmarks.Remove(existing);
                await db.SaveChangesAsync(ct);
            }
            return true;
        }, ct);

        await InvalidateBookmarkCacheAsync(user.OwnerKey, ct);
    }

    public async Task<IReadOnlyList<BookmarkCollection>> GetCollectionsAsync(CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        return await WithDbAsync(async db => (IReadOnlyList<BookmarkCollection>)await db.BookmarkCollections.AsNoTracking()
            .Where(x => x.OwnerKey == user.OwnerKey)
            .OrderBy(x => x.Name)
            .ToListAsync(ct), ct);
    }

    public async Task<BookmarkCollection> CreateCollectionAsync(BookmarkCollection collection, CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        var name = collection.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Collection name is required.");

        return await WithDbAsync(async db =>
        {
            var existing = await db.BookmarkCollections.AsNoTracking()
                .FirstOrDefaultAsync(x => x.OwnerKey == user.OwnerKey && x.Name == name, ct);
            if (existing is not null)
                throw new InvalidOperationException($"A collection named '{name}' already exists.");

            var entity = new BookmarkCollection
            {
                Name = name,
                Description = collection.Description?.Trim() ?? string.Empty,
                ColorTag = string.IsNullOrWhiteSpace(collection.ColorTag) ? "gold" : collection.ColorTag.Trim(),
                OwnerKey = user.OwnerKey,
                CreatedUtc = DateTime.UtcNow
            };

            db.BookmarkCollections.Add(entity);
            await db.SaveChangesAsync(ct);
            return entity;
        }, ct);
    }

    public async Task<BookmarkCollection?> UpdateCollectionAsync(BookmarkCollection collection, CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        var name = collection.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Collection name is required.");

        return await WithDbAsync(async db =>
        {
            var existing = await db.BookmarkCollections.FirstOrDefaultAsync(
                x => x.Id == collection.Id && x.OwnerKey == user.OwnerKey, ct);
            if (existing is null)
                return null;

            existing.Name = name;
            existing.Description = collection.Description?.Trim() ?? string.Empty;
            existing.ColorTag = string.IsNullOrWhiteSpace(collection.ColorTag) ? "gold" : collection.ColorTag.Trim();
            await db.SaveChangesAsync(ct);
            return existing;
        }, ct);
    }

    public async Task<bool> DeleteCollectionAsync(int id, CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        return await WithDbAsync(async db =>
        {
            var existing = await db.BookmarkCollections.FirstOrDefaultAsync(
                x => x.Id == id && x.OwnerKey == user.OwnerKey, ct);
            if (existing is null)
                return false;

            var linked = await db.Bookmarks.Where(b => b.CollectionId == id && b.OwnerKey == user.OwnerKey).ToListAsync(ct);
            foreach (var b in linked)
            {
                b.CollectionId = null;
                b.UpdatedUtc = DateTime.UtcNow;
            }

            db.BookmarkCollections.Remove(existing);
            await db.SaveChangesAsync(ct);
            return true;
        }, ct);
    }

    public async Task<IReadOnlyList<RecentlyViewedItem>> GetRecentlyViewedAsync(int limit = 20, CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        return await WithDbAsync(async db => (IReadOnlyList<RecentlyViewedItem>)await db.RecentlyViewed.AsNoTracking()
            .Where(x => x.OwnerKey == user.OwnerKey)
            .OrderByDescending(x => x.ViewedUtc)
            .Take(limit)
            .ToListAsync(ct), ct);
    }

    public async Task RecordViewAsync(EntityKind kind, string slug, string title, string url, CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        await WithDbAsync(async db =>
        {
            var existing = await db.RecentlyViewed.FirstOrDefaultAsync(
                x => x.OwnerKey == user.OwnerKey && x.EntityKind == kind && x.Slug == slug, ct);

            if (existing is not null)
            {
                existing.Title = title;
                existing.Url = url;
                existing.ViewedUtc = DateTime.UtcNow;
            }
            else
            {
                db.RecentlyViewed.Add(new RecentlyViewedItem
                {
                    EntityKind = kind,
                    Slug = slug,
                    Title = title,
                    Url = url,
                    OwnerKey = user.OwnerKey,
                    ViewedUtc = DateTime.UtcNow
                });
            }

            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                db.ChangeTracker.Clear();
                var concurrent = await db.RecentlyViewed.FirstOrDefaultAsync(
                    x => x.OwnerKey == user.OwnerKey && x.EntityKind == kind && x.Slug == slug, ct);
                if (concurrent is not null)
                {
                    concurrent.Title = title;
                    concurrent.Url = url;
                    concurrent.ViewedUtc = DateTime.UtcNow;
                    await db.SaveChangesAsync(ct);
                }
            }

            var stale = await db.RecentlyViewed
                .Where(x => x.OwnerKey == user.OwnerKey)
                .OrderByDescending(x => x.ViewedUtc)
                .Skip(30)
                .ToListAsync(ct);

            if (stale.Count > 0)
            {
                db.RecentlyViewed.RemoveRange(stale);
                await db.SaveChangesAsync(ct);
            }

            return true;
        }, ct);
    }

    public async Task ClearRecentlyViewedAsync(CancellationToken ct = default)
    {
        var user = await GetUserAsync(ct);
        await WithDbAsync(async db =>
        {
            var items = await db.RecentlyViewed.Where(x => x.OwnerKey == user.OwnerKey).ToListAsync(ct);
            if (items.Count > 0)
            {
                db.RecentlyViewed.RemoveRange(items);
                await db.SaveChangesAsync(ct);
            }
            return true;
        }, ct);
    }

    private async Task<T> WithDbAsync<T>(Func<GrailDbContext, Task<T>> action, CancellationToken ct)
    {
        if (_dbFactory is not null)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            return await action(db);
        }

        return await action(_testDb!);
    }

    private async Task InvalidateBookmarkCacheAsync(string ownerKey, CancellationToken ct)
    {
        await _bookmarkCacheGate.WaitAsync(ct);
        try
        {
            _bookmarkedByOwner.Remove(ownerKey);
        }
        finally
        {
            _bookmarkCacheGate.Release();
        }
    }

    private async Task<GrailUserInfo> GetUserAsync(CancellationToken ct)
        => _userContext is not null ? await _userContext.GetCurrentUserAsync(ct) : GrailUserInfo.Guest;

    private static async Task<int?> ValidateOwnedCollectionIdAsync(GrailDbContext db, string ownerKey, int? collectionId, CancellationToken ct)
    {
        if (!collectionId.HasValue)
            return null;

        var owned = await db.BookmarkCollections.AsNoTracking()
            .AnyAsync(c => c.Id == collectionId.Value && c.OwnerKey == ownerKey, ct);
        return owned ? collectionId.Value : null;
    }

    private static async Task<string> GenerateUniqueBookmarkSlugAsync(GrailDbContext db, string ownerKey, EntityKind kind, string title, CancellationToken ct)
    {
        var chars = title.ToLowerInvariant()
            .Select(c => char.IsLetterOrDigit(c) ? c : '-')
            .ToArray();
        var collapsed = string.Join('-', new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
        if (string.IsNullOrWhiteSpace(collapsed))
            collapsed = "bookmark";
        if (collapsed.Length > 90)
            collapsed = collapsed[..90].TrimEnd('-');

        var baseSlug = $"custom-{collapsed}";
        var candidate = baseSlug;
        var suffix = 2;

        while (await db.Bookmarks.AsNoTracking().AnyAsync(
                   x => x.OwnerKey == ownerKey && x.EntityKind == kind && x.Slug == candidate, ct))
        {
            candidate = $"{baseSlug}-{suffix}";
            suffix++;
        }

        return candidate;
    }
}

public sealed class ResourceCatalogService : IResourceCatalogService
{
    private const string VerifiedStamp = "2026-11";

    private static readonly IReadOnlyList<CuratedResourceDto> AllResources =
    [
        // ================= 1. LANGUAGES AREA =================
        new("res-lang-csharp-docs", "languages", "csharp", "Microsoft C# Documentation", "https://learn.microsoft.com/en-us/dotnet/csharp/", "Official Docs", "Microsoft Learn", "Beginner", true, "Official language tour, pattern matching, span/memory guides, and modern .NET specifications.", VerifiedStamp),
        new("res-lang-cpp-ref", "languages", "cpp", "cppreference C++ Language & STL Reference", "https://en.cppreference.com/w/cpp", "Reference / Cheat Sheet", "cppreference", "Intermediate", true, "Authoritative C++ standard library, memory model, move semantics, and container complexity reference.", VerifiedStamp),
        new("res-lang-gdscript-basics", "languages", "gdscript", "GDScript Language Reference", "https://docs.godotengine.org/en/stable/tutorials/scripting/gdscript/gdscript_basics.html", "Official Docs", "Godot Docs", "Beginner", true, "Official syntax specification for signals, coroutines, @export annotations, and Godot types.", VerifiedStamp),
        new("res-lang-lua-manual", "languages", "lua", "Lua 5.4 Reference Manual", "https://www.lua.org/manual/5.4/", "Official Docs", "Lua.org", "Beginner", true, "Compact reference covering tables, metatables, coroutines, and C API embedding.", VerifiedStamp),
        new("res-lang-js-mdn", "languages", "javascript", "MDN JavaScript & Game Loop Guides", "https://developer.mozilla.org/en-US/docs/Web/JavaScript/Guide", "Official Docs", "MDN Web Docs", "Beginner", true, "Thorough browser runtime reference covering closures, typed arrays, and async timing.", VerifiedStamp),
        new("res-lang-python-docs", "languages", "python", "Python 3 Official Documentation", "https://docs.python.org/3/", "Official Docs", "Python Software Foundation", "Beginner", true, "Standard library modules for asset validators, exporters, JSON schemas, and build scripts.", VerifiedStamp),
        new("res-lang-glsl-book", "languages", "glsl", "The Book of Shaders", "https://thebookofshaders.com/", "Book", "Patricio Gonzalez Vivo", "Beginner", true, "Interactive step-by-step introduction to fragment shaders, shaping functions, noise, and color math.", VerifiedStamp),
        new("res-lang-gdquest-gdscript", "languages", "gdscript", "Learn GDScript From Zero", "https://gdquest.github.io/learn-gdscript/", "Tool / Sandbox", "GDQuest", "Beginner", true, "Browser-based interactive coding sandbox that drills GDScript variables, functions, and loops.", VerifiedStamp),
        new("res-lang-eloquent-js", "languages", "javascript", "Eloquent JavaScript Online Edition", "https://eloquentjavascript.net/", "Book", "Marijn Haverbeke", "Intermediate", true, "Deep dive into JavaScript execution semantics, data structures, and HTML5 Canvas programming.", VerifiedStamp),
        new("res-lang-stroustrup-book", "languages", "cpp", "The C++ Programming Language (4th Ed.)", "https://www.stroustrup.com/4th.html", "Book", "Bjarne Stroustrup", "Advanced", false, "Comprehensive hardcover textbook covering C++ abstractions, RAII, templates, and systems design.", VerifiedStamp),

        // Additional Item-Specific Language Resources (guaranteeing >= 6 per language)
        new("res-cs-dotnet-games", "languages", "csharp", ".NET Game Development Hub", "https://dotnet.microsoft.com/en-us/apps/games", "Tool / Sandbox", "Microsoft .NET", "Beginner", true, "Ecosystem overview covering Unity, Godot C#, MonoGame, Stride, and .NET tooling workflows.", VerifiedStamp),
        new("res-cs-memory-span", "languages", "csharp", "Memory<T> & Span<T> Usage Guidelines", "https://learn.microsoft.com/en-us/dotnet/standard/memory-and-spans/memory-t-usage-guidelines", "Reference / Cheat Sheet", "Microsoft Learn", "Advanced", true, "Zero-allocation slicing rules for hot simulation buffers, serialization, and network packets.", VerifiedStamp),
        new("res-cs-indepth", "languages", "csharp", "C# in Depth Articles & Book Guide", "https://csharpindepth.com/", "Book", "Jon Skeet", "Intermediate", false, "Deep technical explorations of delegates, generics, async state machines, and value types.", VerifiedStamp),
        new("res-cs-runtime", "languages", "csharp", "dotnet/runtime Standard Library Source", "https://github.com/dotnet/runtime", "Example Project / Repo", "Microsoft GitHub", "Advanced", true, "Inspect exact List<T>, Dictionary<K,V>, SIMD Vector, and GC implementation details.", VerifiedStamp),
        new("res-cs-benchmarkdotnet", "languages", "csharp", "BenchmarkDotNet Microbenchmark Suite", "https://benchmarkdotnet.org/", "Tool / Sandbox", "BenchmarkDotNet", "Intermediate", true, "Measure allocation bytes/op and nanosecond regressions before optimizing hot gameplay code.", VerifiedStamp),
        new("res-cs-numerics", "languages", "csharp", "System.Numerics Vectors & Matrices API", "https://learn.microsoft.com/en-us/dotnet/api/system.numerics", "Reference / Cheat Sheet", "Microsoft Learn", "Intermediate", true, "Hardware-accelerated Vector2/3/4, Matrix4x4, and Quaternion structs usable in MonoGame and Godot C#.", VerifiedStamp),

        new("res-cpp-learncpp", "languages", "cpp", "LearnCpp.com Modern C++ Curriculum", "https://www.learncpp.com/", "Tutorial / Article", "LearnCpp", "Beginner", true, "Structured free C++ curriculum from pointers and references through smart pointers and templates.", VerifiedStamp),
        new("res-cpp-ue-docs", "languages", "cpp", "Programming with C++ in Unreal Engine", "https://dev.epicgames.com/documentation/en-us/unreal-engine/programming-with-cplusplus-in-unreal-engine", "Official Docs", "Epic Games", "Intermediate", true, "Official bridge covering UCLASS macros, garbage-collected UPROPERTY pointers, and Actor ticks.", VerifiedStamp),
        new("res-cpp-entt", "languages", "cpp", "EnTT Modern C++ ECS Library", "https://github.com/skypjack/entt", "Example Project / Repo", "skypjack GitHub", "Advanced", true, "Production header-only Entity Component System studying sparse-set storage and signal dispatchers.", VerifiedStamp),
        new("res-cpp-isocpp", "languages", "cpp", "Standard C++ Foundation (isocpp.org)", "https://isocpp.org/", "Community / Forum", "ISO C++", "Intermediate", true, "C++ FAQ, standards committee updates, and core portability advice from language designers.", VerifiedStamp),
        new("res-cpp-glm", "languages", "cpp", "GLM OpenGL Mathematics Library", "https://github.com/g-truc/glm", "Example Project / Repo", "g-truc GitHub", "Intermediate", true, "Header-only C++ vector/matrix/quaternion library matching GLSL conventions.", VerifiedStamp),

        new("res-gd-styleguide", "languages", "gdscript", "GDScript Official Style Guide", "https://docs.godotengine.org/en/stable/tutorials/scripting/gdscript/gdscript_styleguide.html", "Reference / Cheat Sheet", "Godot Docs", "Beginner", true, "Official naming conventions, script section ordering, and formatting rules for team readability.", VerifiedStamp),
        new("res-gd-typing", "languages", "gdscript", "Static Typing in GDScript", "https://docs.godotengine.org/en/stable/tutorials/scripting/gdscript/static_typing.html", "Tutorial / Article", "Godot Docs", "Intermediate", true, "Use typed variables, arrays, and return annotations for earlier bug detection and faster VM paths.", VerifiedStamp),
        new("res-gd-demos", "languages", "gdscript", "Official Godot Demo Projects Repository", "https://github.com/godotengine/godot-demo-projects", "Example Project / Repo", "Godot Engine GitHub", "Beginner", true, "Dozen+ downloadable 2D platformer, shader, networking, and UI reference projects.", VerifiedStamp),
        new("res-gd-forum", "languages", "gdscript", "Official Godot Community Forum", "https://forum.godotengine.org/", "Community / Forum", "Godot Foundation", "Beginner", true, "Active Q&A threads, shader troubleshooting, and architecture discussions.", VerifiedStamp),

        new("res-lua-pil", "languages", "lua", "Programming in Lua (First Edition)", "https://www.lua.org/pil/contents.html", "Book", "Roberto Ierusalimschy", "Beginner", true, "Clear explanation of Lua tables, lexical closures, metatables, and object patterns.", VerifiedStamp),
        new("res-lua-defold", "languages", "lua", "Defold Lua Manual for Game Devs", "https://defold.com/manuals/lua/", "Tutorial / Article", "Defold Foundation", "Beginner", true, "Concise practical guide to Lua locals, scoping gotchas, modules, and table memory habits.", VerifiedStamp),
        new("res-lua-luajit", "languages", "lua", "LuaJIT Optimizing Compiler Reference", "https://luajit.org/", "Reference / Cheat Sheet", "LuaJIT Project", "Advanced", true, "FFI bindings, trace JIT tuning, and NYI avoidance patterns for high-FPS Lua games.", VerifiedStamp),
        new("res-lua-love2d", "languages", "lua", "LÖVE 2D Framework Homepage & Repo", "https://love2d.org/", "Tool / Sandbox", "LÖVE Team", "Beginner", true, "Fast open-source Lua 2D framework featuring load/update/draw loop and Box2D bindings.", VerifiedStamp),
        new("res-lua-awesome", "languages", "lua", "Awesome LÖVE2D Libraries & Starters", "https://github.com/love2d-community/awesome-love2d", "Asset / Template Pack", "LÖVE Community", "Intermediate", true, "Curated libraries for camera control, Tiled maps, bump AABB physics, and GUI widgets.", VerifiedStamp),

        new("res-js-canvas", "languages", "javascript", "MDN 2D HTML5 Canvas API", "https://developer.mozilla.org/en-US/docs/Web/API/Canvas_API", "Official Docs", "MDN Web Docs", "Beginner", true, "Complete API guide to paths, transforms, compositing, image drawing, and hit testing.", VerifiedStamp),
        new("res-js-webgl", "languages", "javascript", "MDN WebGL & Shader Rendering Reference", "https://developer.mozilla.org/en-US/docs/Web/API/WebGL_API", "Reference / Cheat Sheet", "MDN Web Docs", "Advanced", true, "Browser GPU programming reference for buffers, VAOs, framebuffers, and WebGL2.", VerifiedStamp),
        new("res-js-phaser", "languages", "javascript", "Phaser HTML5 Game Framework Source", "https://github.com/phaserjs/phaser", "Example Project / Repo", "Phaser Studio", "Beginner", true, "Inspect battle-tested WebGL/Canvas sprite batching, Arcade Physics, and tilemap loaders.", VerifiedStamp),
        new("res-js-excalibur", "languages", "javascript", "Excalibur TypeScript 2D Engine", "https://github.com/excaliburjs/Excalibur", "Example Project / Repo", "ExcaliburJS", "Intermediate", true, "Open-source TypeScript engine study for clean ECS, fixed-step actors, and browser input.", VerifiedStamp),

        new("res-py-pygame-ce", "languages", "python", "Pygame-CE Official Documentation", "https://pyga.me/docs/", "Official Docs", "Pygame Community", "Beginner", true, "Fast SDL-backed 2D Python library reference for Surfaces, Rects, Vectors, and Mixers.", VerifiedStamp),
        new("res-py-blender", "languages", "python", "Blender Python (bpy) Pipeline API", "https://docs.blender.org/api/current/", "Tool / Sandbox", "Blender Foundation", "Intermediate", true, "Automate batch FBX/glTF exports, LOD generation, and collision socket validation.", VerifiedStamp),
        new("res-py-arcade", "languages", "python", "Python Arcade 2D Framework Docs", "https://api.arcade.academy/en/latest/", "Example Project / Repo", "Python Arcade", "Beginner", true, "Modern hardware-accelerated OpenGL Python 2D framework with built-in sprite physics examples.", VerifiedStamp),
        new("res-py-profile", "languages", "python", "cProfile & Python Performance Profilers", "https://docs.python.org/3/library/profile.html", "Reference / Cheat Sheet", "Python Docs", "Intermediate", true, "Locate hot loops in Pygame prototypes and offline asset processing scripts.", VerifiedStamp),
        new("res-py-pygame-repo", "languages", "python", "Pygame Community Edition Repository", "https://github.com/pygame-community/pygame-ce", "Community / Forum", "Pygame Community", "Intermediate", true, "Actively maintained Python game runtime source, discussions, and wheel releases.", VerifiedStamp),

        new("res-glsl-khronos", "languages", "glsl", "OpenGL 4 & GLSL Reference Pages", "https://registry.khronos.org/OpenGL-Refpages/gl4/", "Official Docs", "Khronos Group", "Intermediate", true, "Authoritative function signatures for mix, smoothstep, dFdx/dFdy, and texture sampling.", VerifiedStamp),
        new("res-glsl-sdf2d", "languages", "glsl", "Inigo Quilez 2D Signed Distance Functions", "https://iquilezles.org/articles/distfunctions2d/", "Shader / Math Playground", "Inigo Quilez", "Intermediate", true, "Exact analytical SDF formulas for circles, rounded boxes, capsules, and smooth booleans.", VerifiedStamp),
        new("res-glsl-learnopengl", "languages", "glsl", "LearnOpenGL Shader Fundamentals", "https://learnopengl.com/Getting-started/Shaders", "Tutorial / Article", "LearnOpenGL", "Beginner", true, "Clear visual breakdown of vertex outputs, fragment interpolation, and uniform buffers.", VerifiedStamp),
        new("res-glsl-godot-shading", "languages", "glsl", "Godot Shading Language Reference", "https://docs.godotengine.org/en/stable/tutorials/shaders/shader_reference/shading_language.html", "Reference / Cheat Sheet", "Godot Docs", "Intermediate", true, "GLSL ES 3.0 extensions, render modes, hints, and built-in uniforms for 2D/3D shaders.", VerifiedStamp),
        new("res-glsl-wikibook", "languages", "glsl", "GLSL Programming Wikibook", "https://en.wikibooks.org/wiki/GLSL_Programming", "Book", "Wikibooks", "Intermediate", true, "Applied shader recipes spanning Phong lighting, normal mapping, and post-process passes.", VerifiedStamp),

        // ================= 2. ENGINES AREA =================
        new("res-eng-unity-manual", "engines", "unity", "Unity Official Engine Manual", "https://docs.unity3d.com/Manual/index.html", "Official Docs", "Unity Technologies", "Beginner", true, "Core architecture reference for Prefabs, Scenes, URP lighting, and ScriptableObjects.", VerifiedStamp),
        new("res-eng-godot-docs", "engines", "godot", "Godot Engine 4 Stable Documentation", "https://docs.godotengine.org/en/stable/", "Official Docs", "Godot Foundation", "Beginner", true, "Complete documentation for Nodes, Scene Tree lifecycle, Signals, Physics, and Export.", VerifiedStamp),
        new("res-eng-unreal-docs", "engines", "unreal", "Unreal Engine 5 Official Documentation", "https://dev.epicgames.com/documentation/en-us/unreal-engine/", "Official Docs", "Epic Games", "Intermediate", true, "Official documentation covering Gameplay Framework, Lumen, Nanite, Enhanced Input, and UHT.", VerifiedStamp),
        new("res-eng-monogame-docs", "engines", "monogame", "MonoGame Official Framework Docs", "https://docs.monogame.net", "Official Docs", "MonoGame Foundation", "Intermediate", true, "Setup guides, Content Pipeline workflows, and DesktopGL/Console platform backends.", VerifiedStamp),
        new("res-eng-catlikecoding", "engines", "unity", "Catlike Coding Unity C# Tutorials", "https://catlikecoding.com/unity/tutorials/", "Tutorial / Article", "Catlike Coding", "Intermediate", true, "Deep written series covering movement physics, custom SRP rendering, meshes, and pseudonoise.", VerifiedStamp),
        new("res-eng-unreal-learning", "engines", "unreal", "Epic Games Developer Learning Portal", "https://dev.epicgames.com/community/unreal-engine/learning", "Course / Video", "Epic Games", "Beginner", true, "Official guided video courses and sample breakdowns authored by Epic engineers.", VerifiedStamp),
        new("res-eng-unity-openproject", "engines", "unity", "Unity Open Project: Chop Chop", "https://github.com/UnityTechnologies/open-project-1", "Example Project / Repo", "Unity GitHub", "Intermediate", true, "Full open-source action-adventure demonstrating ScriptableObject channels and state machines.", VerifiedStamp),
        new("res-eng-monogame-samples", "engines", "monogame", "Official MonoGame Samples Repository", "https://github.com/MonoGame/MonoGame.Samples", "Example Project / Repo", "MonoGame GitHub", "Beginner", true, "Reference Platformer2D, NeonShooter, and Shader samples maintained by MonoGame.", VerifiedStamp),
        new("res-eng-gdcvault", "engines", "unreal", "GDC Vault Engine Architecture Talks", "https://www.gdcvault.com/", "Course / Video", "GDC", "Advanced", true, "Free postmortems and engineering talks from indie teams and AAA engine architects.", VerifiedStamp),

        // Additional Item-Specific Engine Resources (>= 6 per engine)
        new("res-u-scriptref", "engines", "unity", "Unity C# Scripting API Reference", "https://docs.unity3d.com/ScriptReference/", "Reference / Cheat Sheet", "Unity Technologies", "Beginner", true, "Searchable API specification for MonoBehaviour, Physics2D, Vector3, and Coroutines.", VerifiedStamp),
        new("res-u-learn", "engines", "unity", "Unity Learn Official Pathways", "https://learn.unity.com/", "Course / Video", "Unity Technologies", "Beginner", true, "Guided role-based pathways covering Junior Programmer, Creative Core, and Shaders.", VerifiedStamp),
        new("res-u-execorder", "engines", "unity", "Unity Event Function Execution Order", "https://docs.unity3d.com/Manual/ExecutionOrder.html", "Reference / Cheat Sheet", "Unity Manual", "Intermediate", true, "Exact lifecycle ordering from Awake and FixedUpdate through LateUpdate and OnDestroy.", VerifiedStamp),

        new("res-g-physics", "engines", "godot", "Godot 2D/3D Physics Introduction", "https://docs.godotengine.org/en/stable/tutorials/physics/physics_introduction.html", "Tutorial / Article", "Godot Docs", "Beginner", true, "Clear contrast between CharacterBody2D, RigidBody2D, StaticBody2D, and Area2D sensors.", VerifiedStamp),
        new("res-g-sceneorg", "engines", "godot", "Godot Scene Organization Best Practices", "https://docs.godotengine.org/en/stable/tutorials/best_practices/scene_organization.html", "Reference / Cheat Sheet", "Godot Docs", "Intermediate", true, "Signals up / call down guidelines, dependency decoupled scenes, and instancing patterns.", VerifiedStamp),
        new("res-g-assetlib", "engines", "godot", "Godot Official Asset Library", "https://godotengine.org/asset-library/asset", "Asset / Template Pack", "Godot Foundation", "Beginner", true, "Open-source MIT/CC0 addons, debug drawers, tile plugins, and state-machine utilities.", VerifiedStamp),
        new("res-g-charbody2d", "engines", "godot", "CharacterBody2D API Reference", "https://docs.godotengine.org/en/stable/classes/class_characterbody2d.html", "Official Docs", "Godot Docs", "Beginner", true, "Full properties for floor_snap_length, wall_min_slide_angle, and move_and_slide().", VerifiedStamp),
        new("res-g-nodes", "engines", "godot", "Nodes & Scenes Step-by-Step Guide", "https://docs.godotengine.org/en/stable/getting_started/step_by_step/nodes_and_scenes.html", "Tutorial / Article", "Godot Docs", "Beginner", true, "Essential mental model for composing reusable characters, bullets, and HUD panels.", VerifiedStamp),

        new("res-ue-framework", "engines", "unreal", "Unreal Engine Gameplay Framework", "https://dev.epicgames.com/documentation/en-us/unreal-engine/gameplay-framework-in-unreal-engine", "Reference / Cheat Sheet", "Epic Games", "Intermediate", true, "Responsibilities of GameMode, GameState, PlayerController, Pawn, Character, and HUD.", VerifiedStamp),
        new("res-ue-stat", "engines", "unreal", "Unreal Stat Profiling Console Commands", "https://dev.epicgames.com/documentation/en-us/unreal-engine/stat-commands-in-unreal-engine", "Tool / Sandbox", "Epic Games", "Intermediate", true, "Measure game thread, draw thread, GPU stalls, and memory usage in real time.", VerifiedStamp),
        new("res-ue-gas", "engines", "unreal", "tranek's Unreal GAS Documentation", "https://github.com/tranek/GASDocumentation", "Example Project / Repo", "Community GitHub", "Advanced", true, "Definitive community guide and sample project for Unreal Gameplay Ability System.", VerifiedStamp),
        new("res-ue-lifecycle", "engines", "unreal", "Unreal Actor Lifecycle Flowchart", "https://dev.epicgames.com/documentation/en-us/unreal-engine/unreal-engine-actor-lifecycle", "Tutorial / Article", "Epic Games", "Intermediate", true, "Traces BeginPlay, Tick, PostInitializeComponents, and EndPlay garbage collection.", VerifiedStamp),

        new("res-mg-api", "engines", "monogame", "MonoGame C# Class Library API", "https://docs.monogame.net/api/", "Reference / Cheat Sheet", "MonoGame Docs", "Intermediate", true, "Signatures for SpriteBatch, Texture2D, GraphicsDevice, Matrix, and ContentManager.", VerifiedStamp),
        new("res-mg-whitaker", "engines", "monogame", "RB Whitaker's MonoGame Tutorials", "https://rbwhitaker.wikidot.com/monogame-tutorials", "Tutorial / Article", "RB Whitaker", "Beginner", true, "Practical lessons on SpriteBatching, sprite animations, 3D cameras, and collision math.", VerifiedStamp),
        new("res-mg-community", "engines", "monogame", "MonoGame Community Discourse", "https://community.monogame.net/", "Community / Forum", "MonoGame", "Beginner", true, "Shader Effect debugging, Content Pipeline tips, and indie showcases.", VerifiedStamp),
        new("res-mg-counters", "engines", "monogame", "dotnet-counters Runtime Telemetry CLI", "https://learn.microsoft.com/en-us/dotnet/core/diagnostics/dotnet-counters", "Tool / Sandbox", "Microsoft Learn", "Advanced", true, "Monitor Gen0/1/2 GC collections and allocation rates live on DesktopGL MonoGame apps.", VerifiedStamp),

        // ================= 3. GRAPHICS & SHADERS =================
        new("res-gfx-learnopengl", "graphics", null, "LearnOpenGL Complete Graphics Book", "https://learnopengl.com/", "Book", "Joey de Vries", "Beginner", true, "Gold-standard modern pipeline tutorial from VAOs and textures through PBR and deferred shading.", VerifiedStamp),
        new("res-gfx-vulkan", "graphics", null, "Official Khronos Vulkan Tutorial", "https://docs.vulkan.org/tutorial/latest/00_Introduction.html", "Official Docs", "Khronos Group", "Advanced", true, "Explicit synchronization, command buffers, swapchains, and descriptor set architecture.", VerifiedStamp),
        new("res-gfx-renderdoc", "graphics", null, "RenderDoc Frame Debugger", "https://renderdoc.org/", "Tool / Sandbox", "Baldur Karlsson", "Intermediate", true, "Essential MIT GPU frame capture tool to inspect draw calls, render targets, and shader registers.", VerifiedStamp),
        new("res-gfx-iquilez", "graphics", null, "Inigo Quilez Graphics & SDF Articles", "https://iquilezles.org/articles/", "Shader / Math Playground", "Inigo Quilez", "Advanced", true, "Analytical fog, procedural palettes, raymarching, normals, and signed distance tricks.", VerifiedStamp),
        new("res-gfx-bgfx", "graphics", null, "bgfx Cross-Platform Renderer Source", "https://github.com/bkaradzic/bgfx", "Example Project / Repo", "bkaradzic GitHub", "Advanced", true, "Clean C++ render-backend abstraction across Direct3D, Vulkan, Metal, and OpenGL.", VerifiedStamp),
        new("res-gfx-godot-shaders", "graphics", null, "Godot 4 Shader Tutorials & Docs", "https://docs.godotengine.org/en/stable/tutorials/shaders/index.html", "Official Docs", "Godot Docs", "Beginner", true, "Intro to screen-reading shaders, Spatial PBR outputs, and CanvasItem fragment effects.", VerifiedStamp),
        new("res-gfx-unity-shaders", "graphics", null, "Unity Shader Fundamentals Manual", "https://docs.unity3d.com/Manual/ShadersOverview.html", "Official Docs", "Unity Manual", "Beginner", true, "How ShaderLab, HLSL subprograms, render queues, and SRP Batcher fit together.", VerifiedStamp),
        new("res-gfx-vulkan-org", "graphics", null, "Khronos Vulkan Ecosystem Hub", "https://www.vulkan.org/", "Community / Forum", "Khronos Group", "Intermediate", true, "SDK downloads, validation layers, glslang compilers, and driver tools.", VerifiedStamp),

        // ================= 4. GAME MATH & PHYSICS =================
        new("res-math-gamemath", "math", null, "3D Math Primer for Graphics & Game Dev", "https://gamemath.com/", "Book", "Fletcher Dunn & Ian Parberry", "Beginner", true, "Free complete interactive edition explaining vectors, matrices, quaternions, and geometric spaces.", VerifiedStamp),
        new("res-math-immersive", "math", null, "Immersive Linear Algebra", "https://immersivemath.com/ila/index.html", "Book", "J. Ström, K. Åström, T. Akenine-Möller", "Beginner", true, "Visual, interactive linear algebra diagrams covering dot products, projections, and basis transforms.", VerifiedStamp),
        new("res-math-redblob", "math", null, "Red Blob Games Interactive Math Guides", "https://www.redblobgames.com/", "Shader / Math Playground", "Amit Patel", "Beginner", true, "Hands-on interactive visualizations for grids, A* pathfinding, hexes, and procedural maps.", VerifiedStamp),
        new("res-math-3b1b", "math", null, "Essence of Linear Algebra Series", "https://www.3blue1brown.com/topics/linear-algebra", "Course / Video", "3Blue1Brown", "Beginner", true, "Intuitive geometric mastery of linear transformations, determinants, and cross products.", VerifiedStamp),
        new("res-math-acegikmo", "math", null, "Freya Holmér Math & Shader Explanations", "https://acegikmo.com/", "Course / Video", "Freya Holmér", "Intermediate", true, "Clear explanations of Bezier splines, dot/cross product geometry, and frame-rate damping.", VerifiedStamp),
        new("res-math-fged", "math", null, "Foundations of Game Engine Development", "https://foundationsofgameenginedev.com/", "Book", "Eric Lengyel", "Advanced", false, "Paid textbook volumes on game engine mathematics, grassmann algebra, transforms, and rendering.", VerifiedStamp),
        new("res-math-easings", "math", null, "Easing Functions Reference", "https://easings.net/", "Reference / Cheat Sheet", "Easings.net", "Beginner", true, "Visual curves and formulas for Quad, Cubic, Back, Bounce, and Elastic UI/gameplay juice.", VerifiedStamp),
        new("res-math-sat", "math", null, "Separating Axis Theorem (SAT) Tutorial", "https://dyn4j.org/2010/01/sat/", "Tutorial / Article", "dyn4j", "Intermediate", true, "Detailed derivation of Minimum Translation Vector (MTV) polygon collision response.", VerifiedStamp),
        new("res-math-rcd", "math", null, "Real-Time Collision Detection", "https://realtimecollisiondetection.net/", "Book", "Christer Ericson", "Advanced", false, "Industry bible for swept AABBs, GJK, BVH trees, and robust floating-point tolerances.", VerifiedStamp),

        // ================= 5. ARCHITECTURE & SYSTEMS =================
        new("res-arch-timestep", "architecture", null, "Fix Your Timestep! Definitive Guide", "https://gafferongames.com/post/fix_your_timestep/", "Tutorial / Article", "Glenn Fiedler", "Beginner", true, "Explains physics accumulator loops, spiral-of-death clamping, and render interpolation alpha.", VerifiedStamp),
        new("res-arch-dod", "architecture", null, "Data-Oriented Design Online Book", "https://www.dataorienteddesign.com/dodbook/", "Book", "Richard Fabian", "Advanced", true, "Cache lines, SOA transforms, eliminating pointer chasing, and batch processing.", VerifiedStamp),
        new("res-arch-ecsfaq", "architecture", null, "Sander Mertens' ECS FAQ", "https://github.com/SanderMertens/ecs-faq", "Reference / Cheat Sheet", "Sander Mertens", "Intermediate", true, "Architecture FAQ contrasting archetypes vs sparse sets, queries, and relationships.", VerifiedStamp),
        new("res-arch-arch", "architecture", null, "Arch High-Performance C# ECS", "https://github.com/genaray/Arch", "Example Project / Repo", "genaray GitHub", "Intermediate", true, "Chunk-based C# ECS framework usable inside Godot C#, MonoGame, and Unity.", VerifiedStamp),
        new("res-arch-flecs", "architecture", null, "Flecs C/C++ ECS Framework", "https://github.com/SanderMertens/flecs", "Example Project / Repo", "Sander Mertens", "Advanced", true, "Study archetype tables, parent-child hierarchies, and built-in entity inspectors.", VerifiedStamp),
        new("res-arch-save", "architecture", null, "Godot Save Systems & Security Guide", "https://docs.godotengine.org/en/stable/tutorials/io/saving_games.html", "Official Docs", "Godot Docs", "Beginner", true, "Compares JSON vs Binary serialization, safe schema migration, and user:// storage.", VerifiedStamp),
        new("res-arch-netcode", "architecture", null, "Client-Server Game Architecture Series", "https://www.gabrielgambetta.com/client-server-game-architecture.html", "Tutorial / Article", "Gabriel Gambetta", "Intermediate", true, "Authoritative servers, client-side prediction, server reconciliation, and entity interpolation.", VerifiedStamp),
        new("res-arch-gameloop", "architecture", null, "Game Loop Architecture Pattern", "https://gameprogrammingpatterns.com/game-loop.html", "Book", "Robert Nystrom", "Beginner", true, "Clean diagrams distinguishing fixed update ticks from variable render updates.", VerifiedStamp),

        // ================= 6. GAMEPLAY MECHANICS =================
        new("res-mech-celeste", "mechanics", null, "Celeste & TowerFall 2D Physics Architecture", "https://maddymakesgames.com/articles/celeste_and_towerfall_physics/index.html", "Tutorial / Article", "Maddy Thorson", "Intermediate", true, "Integer pixel sub-remainder movement, solid riders, corner correction, and crisp feel.", VerifiedStamp),
        new("res-mech-gmtk", "mechanics", null, "GMTK Platformer Toolkit Sandbox", "https://gmtk.itch.io/platformer-toolkit", "Tool / Sandbox", "Mark Brown (GMTK)", "Beginner", true, "Playable live physics parameter playground for coyote time, air drag, and jump apex gravity.", VerifiedStamp),
        new("res-mech-juice", "mechanics", null, "Juice It or Lose It — Game Feel Mechanics", "https://www.youtube.com/watch?v=AJdEqssNZ-U", "Course / Video", "GDC / Martin Jonasson & Petri Purho", "Beginner", true, "Live demonstration adding hitstop, camera shake, squash-and-stretch, and anticipation.", VerifiedStamp),
        new("res-mech-astar", "mechanics", null, "Red Blob Games Introduction to A*", "https://www.redblobgames.com/pathfinding/a-star/introduction.html", "Shader / Math Playground", "Amit Patel", "Beginner", true, "Interactive step-by-step BFS, Dijkstra, and A* heuristic pathfinding for enemy AI.", VerifiedStamp),
        new("res-mech-input", "mechanics", null, "Unity Input System Package Docs", "https://docs.unity3d.com/Packages/com.unity.inputsystem@latest", "Official Docs", "Unity Technologies", "Intermediate", true, "Action maps, control schemes, gamepad deadzones, and rebinding workflows.", VerifiedStamp),
        new("res-mech-kenney", "mechanics", null, "Kenney CC0 Prototype Sprites & Audio", "https://kenney.nl/assets", "Asset / Template Pack", "Kenney.nl", "Beginner", true, "Over 40,000 zero-attribution CC0 tilesets, UI controls, 3D props, and sound effects.", VerifiedStamp),
        new("res-mech-damage", "mechanics", null, "Combat Damage & Crit Formula Analysis", "https://www.redblobgames.com/articles/probability/damage-rolls.html", "Tutorial / Article", "Red Blob Games", "Beginner", true, "Probabilistic armor mitigation curves, dice distributions, and RPG balance intuition.", VerifiedStamp),
        new("res-mech-video-math", "mechanics", null, "Squirrel Eiserloh Math for Game Programmers", "https://www.youtube.com/watch?v=rX0ItVEVjHc", "Course / Video", "GDC Talk", "Intermediate", true, "GDC classic on normalization, Juicy Easing Curves, and RNG Seeded PRNG noise.", VerifiedStamp),

        // ================= 7. SCENE BLUEPRINTS =================
        new("res-bp-godot-scenes", "blueprints", null, "Godot Nodes, Scenes & Instancing", "https://docs.godotengine.org/en/stable/getting_started/step_by_step/nodes_and_scenes.html", "Official Docs", "Godot Docs", "Beginner", true, "How deep node hierarchies keep CollisionShapes, Timers, and Visuals cleanly encapsulated.", VerifiedStamp),
        new("res-bp-unity-prefabs", "blueprints", null, "Unity Prefabs & Nested Variants Manual", "https://docs.unity3d.com/Manual/Prefabs.html", "Official Docs", "Unity Manual", "Beginner", true, "Composable prefab hierarchies, variant overrides, and asset reuse across levels.", VerifiedStamp),
        new("res-bp-gdquest-ec", "blueprints", null, "Godot Entity-Component Composition", "https://gdquest.com/tutorial/godot/design-patterns/entity-component-pattern/", "Tutorial / Article", "GDQuest", "Intermediate", true, "Build modular HealthBox, HurtBox, VelocityComponent, and HitFlash child nodes.", VerifiedStamp),
        new("res-bp-so", "blueprints", null, "Unity ScriptableObject Shared Assets", "https://docs.unity3d.com/Manual/class-ScriptableObject.html", "Tutorial / Article", "Unity Manual", "Intermediate", true, "Inject shared immutable config containers across enemy and weapon prefab blueprints.", VerifiedStamp),
        new("res-bp-scenegraph", "blueprints", null, "Scene Graph Data Structure Overview", "https://en.wikipedia.org/wiki/Scene_graph", "Reference / Cheat Sheet", "Wikipedia", "Beginner", true, "Foundational concepts behind parent-child transform propagation and spatial culling.", VerifiedStamp),
        new("res-bp-ue-lifecycle", "blueprints", null, "Unreal Actor & Component Composition", "https://dev.epicgames.com/documentation/en-us/unreal-engine/unreal-engine-actor-lifecycle", "Official Docs", "Epic Games", "Intermediate", true, "Subobject creation, SceneComponent attachment hierarchies, and Blueprint extension.", VerifiedStamp),
        new("res-bp-godot-org", "blueprints", null, "Godot Scene Tree Communication Rules", "https://docs.godotengine.org/en/stable/tutorials/best_practices/scene_organization.html", "Reference / Cheat Sheet", "Godot Docs", "Intermediate", true, "Avoid brittle get_node(\"../../../\") lookups by emitting typed upward signals.", VerifiedStamp),
        new("res-bp-kenney-ui", "blueprints", null, "Kenney UI & HUD Prefab Icons Pack", "https://kenney.nl/assets", "Asset / Template Pack", "Kenney.nl", "Beginner", true, "CC0 vector and raster bars, frames, and controller glyphs ready for HUD blueprints.", VerifiedStamp),

        // ================= 8. LIVE SIMULATIONS / DEMOS =================
        new("res-demo-raf", "demos", null, "MDN requestAnimationFrame Guide", "https://developer.mozilla.org/en-US/docs/Web/API/Window/requestAnimationFrame", "Official Docs", "MDN Web Docs", "Beginner", true, "How browser vertical-sync timing drives deterministic 60/120Hz canvas simulations.", VerifiedStamp),
        new("res-demo-2dcol", "demos", null, "MDN 2D Collision Detection Techniques", "https://developer.mozilla.org/en-US/docs/Games/Techniques/2D_collision_detection", "Tutorial / Article", "MDN Web Docs", "Beginner", true, "AABB, Circle, and SAT collision recipes directly runnable in interactive Canvas sketches.", VerifiedStamp),
        new("res-demo-visibility", "demos", null, "2D Visibility & Raycast Shadow Simulation", "https://www.redblobgames.com/articles/visibility/", "Shader / Math Playground", "Red Blob Games", "Intermediate", true, "Interactive sweep-angle visibility polygon algorithm for stealth and FOV demos.", VerifiedStamp),
        new("res-demo-matter", "demos", null, "Matter.js 2D Rigid Body Web Engine", "https://brm.io/matter-js/", "Tool / Sandbox", "Liam Brummitt", "Beginner", true, "Interactive HTML5 physics sandbox for testing constraints, restitution, and friction.", VerifiedStamp),
        new("res-demo-babylon", "demos", null, "Babylon.js Interactive WebGL Docs", "https://doc.babylonjs.com/", "Official Docs", "BabylonJS", "Intermediate", true, "Browser 3D sandbox documentation covering cameras, gizmos, and PBR materials.", VerifiedStamp),
        new("res-demo-canvas", "demos", null, "Canvas 2D State & Transforms Reference", "https://developer.mozilla.org/en-US/docs/Web/API/Canvas_API", "Reference / Cheat Sheet", "MDN Web Docs", "Beginner", true, "Save/restore camera matrix stack, crisp vector strokes, and DPR scaling.", VerifiedStamp),
        new("res-demo-gmtk", "demos", null, "GMTK Interactive Platformer Physics", "https://gmtk.itch.io/platformer-toolkit", "Tool / Sandbox", "GMTK", "Beginner", true, "Hands-on slider sandbox demonstrating every platformer feel knob live.", VerifiedStamp),
        new("res-demo-sat", "demos", null, "SAT & MTV Overlap Resolution Guide", "https://dyn4j.org/2010/01/sat/", "Tutorial / Article", "dyn4j", "Intermediate", true, "Math behind convex polygon separation and smooth sliding contact normals.", VerifiedStamp),

        // ================= 9. PROJECT FORGE AREA =================
        new("res-forge-dotnetnew", "forge", null, ".NET CLI Project Template Scaffolding", "https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-new", "Official Docs", "Microsoft Learn", "Beginner", true, "Create clean .csproj solutions, target frameworks, and solution files from terminal.", VerifiedStamp),
        new("res-forge-unity-git", "forge", null, "Official Unity .gitignore Template", "https://github.com/github/gitignore/blob/main/Unity.gitignore", "Reference / Cheat Sheet", "GitHub Templates", "Beginner", true, "Prevents committing multi-gigabyte Library/ and Temp/ caches alongside starter zips.", VerifiedStamp),
        new("res-forge-godot-vcs", "forge", null, "Godot Version Control & .gitignore Guide", "https://docs.godotengine.org/en/stable/tutorials/best_practices/version_control_systems.html", "Official Docs", "Godot Docs", "Beginner", true, "Exclude .godot/ import caches while keeping .uid and project.godot tracked cleanly.", VerifiedStamp),
        new("res-forge-ubt", "forge", null, "Unreal Build Tool (.Build.cs & Modules)", "https://dev.epicgames.com/documentation/en-us/unreal-engine/unreal-build-tool-in-unreal-engine", "Official Docs", "Epic Games", "Advanced", true, "How Unreal's C# Target.cs and Build.cs modules link engine dependencies cleanly.", VerifiedStamp),
        new("res-forge-export", "forge", null, "Godot Cross-Platform Export Guide", "https://docs.godotengine.org/en/stable/tutorials/export/exporting_projects.html", "Tutorial / Article", "Godot Docs", "Intermediate", true, "Package Windows, Linux, macOS, and WebAssembly HTML5 builds from your starter.", VerifiedStamp),
        new("res-forge-gameci", "forge", null, "GameCI Automated Engine Build Pipelines", "https://game.ci", "Tool / Sandbox", "GameCI", "Intermediate", true, "GitHub Actions workflows for automated headless Unity/Godot tests and builds.", VerifiedStamp),
        new("res-forge-license", "forge", null, "Choose a License for Open Starter Repos", "https://choosealicense.com", "Reference / Cheat Sheet", "GitHub", "Beginner", true, "Quick comparison of MIT, Apache 2.0, GPLv3, and CC0 licenses included in Forge zips.", VerifiedStamp),
        new("res-forge-lfs", "forge", null, "Git LFS Large Binary Asset Setup", "https://git-lfs.com", "Tool / Sandbox", "Git LFS", "Beginner", true, "Track .png, .wav, .fbx, and .blend assets smoothly without bloating Git history.", VerifiedStamp),

        // ================= 10. CODE SNIPPETS =================
        new("res-snip-csharp", "snippets", null, "C# Language Reference & Collections", "https://learn.microsoft.com/en-us/dotnet/csharp/", "Official Docs", "Microsoft Learn", "Beginner", true, "Authoritative C# syntax reference for Dictionary, Queue, Span<T>, and MathF.", VerifiedStamp),
        new("res-snip-mathf", "snippets", null, "System.MathF Single-Precision Reference", "https://learn.microsoft.com/en-us/dotnet/api/system.mathf", "Reference / Cheat Sheet", "Microsoft Learn", "Beginner", true, "Single-precision Sin, Cos, Atan2, Exp, and Clamp functions for 60fps math.", VerifiedStamp),
        new("res-snip-bitwise", "snippets", null, "MDN Bitwise Masks & Layer Flags Guide", "https://developer.mozilla.org/en-US/docs/Web/JavaScript/Reference/Operators/Bitwise_AND", "Tutorial / Article", "MDN Web Docs", "Beginner", true, "Understand collision layer bitmasks (`layer & mask != 0`) across Unity, Godot, and C#.", VerifiedStamp),
        new("res-snip-cppref", "snippets", null, "C/C++ Fixed-Width Integer Types Reference", "https://en.cppreference.com/w/c", "Reference / Cheat Sheet", "cppreference", "Intermediate", true, "Deterministic uint32_t masks, bit shifts, and cross-platform header definitions.", VerifiedStamp),
        new("res-snip-easings", "snippets", null, "Interactive Easing Curve Snippets", "https://easings.net/", "Shader / Math Playground", "Easings.net", "Beginner", true, "Copy-paste mathematical smoothing functions for UI tweens, hit flashes, and camera zoom.", VerifiedStamp),
        new("res-snip-damage", "snippets", null, "Game Balance & Damage Roll Formulas", "https://www.redblobgames.com/articles/probability/damage-rolls.html", "Tutorial / Article", "Red Blob Games", "Beginner", true, "Practical math snippets for RPG mitigation, crit scaling, and clamped drops.", VerifiedStamp),
        new("res-snip-gdscript", "snippets", null, "GDScript Typed Snippets Style Guide", "https://docs.godotengine.org/en/stable/tutorials/scripting/gdscript/static_typing.html", "Official Docs", "Godot Docs", "Intermediate", true, "Clean typed signal and resource declarations for drop-in Godot snippets.", VerifiedStamp),
        new("res-snip-pool", "snippets", null, "Game Programming Patterns: Object Pool", "https://gameprogrammingpatterns.com/object-pool.html", "Book", "Robert Nystrom", "Intermediate", true, "Canonical implementation notes on contiguous free-list projectile pooling.", VerifiedStamp),

        // ================= 11. DESIGN PATTERNS =================
        new("res-pat-contents", "patterns", null, "Game Programming Patterns Full Online Book", "https://gameprogrammingpatterns.com/contents.html", "Book", "Robert Nystrom", "Beginner", true, "Complete free web book dissecting every core game design & optimization pattern.", VerifiedStamp),
        new("res-pat-state", "patterns", null, "State & Pushdown Automaton Pattern", "https://gameprogrammingpatterns.com/state.html", "Tutorial / Article", "Robert Nystrom", "Beginner", true, "Replace boolean state flags with clean Enter/Update/Exit Finite State Machines.", VerifiedStamp),
        new("res-pat-observer", "patterns", null, "Observer Pattern & Signals Architecture", "https://gameprogrammingpatterns.com/observer.html", "Tutorial / Article", "Robert Nystrom", "Beginner", true, "Broadcast damage, score, and death events cleanly without UI-to-Player coupling.", VerifiedStamp),
        new("res-pat-command", "patterns", null, "Command Pattern for Rebinding & Replay", "https://gameprogrammingpatterns.com/command.html", "Tutorial / Article", "Robert Nystrom", "Beginner", true, "Turn player inputs into rebindable, undoable, and serializable command streams.", VerifiedStamp),
        new("res-pat-locality", "patterns", null, "Data Locality Pattern for Cache Speed", "https://gameprogrammingpatterns.com/data-locality.html", "Book", "Robert Nystrom", "Advanced", true, "Contiguous array traversal vs pointer-chasing virtual update loops.", VerifiedStamp),
        new("res-pat-unity-demo", "patterns", null, "Unity Official Design Patterns Sample Repo", "https://github.com/Unity-Technologies/game-programming-patterns-demo", "Example Project / Repo", "Unity Technologies", "Intermediate", true, "Runnable Unity scenes demonstrating ObjectPool, Command, State, MVP, and Dirty Flag.", VerifiedStamp),
        new("res-pat-spatial", "patterns", null, "Spatial Partition Grid & Quadtree Pattern", "https://gameprogrammingpatterns.com/spatial-partition.html", "Tutorial / Article", "Robert Nystrom", "Intermediate", true, "Cut broadphase O(N^2) neighbor queries down to fast local cell lookups.", VerifiedStamp),
        new("res-pat-component", "patterns", null, "Component Composition Architecture Pattern", "https://gameprogrammingpatterns.com/component.html", "Tutorial / Article", "Robert Nystrom", "Intermediate", true, "Break monolithic Player god-classes into focused Physics, Input, and Render components.", VerifiedStamp),

        // ================= 12. DEBUGGING & PROFILING =================
        new("res-dbg-godot", "debugging", null, "Godot 4 Debugging & Monitors Overview", "https://docs.godotengine.org/en/stable/tutorials/scripting/debug/overview_of_debugging_tools.html", "Official Docs", "Godot Docs", "Beginner", true, "Remote scene tree live inspection, script debugger, VRAM monitors, and collision overlays.", VerifiedStamp),
        new("res-dbg-unity", "debugging", null, "Unity CPU & Memory Profiler Manual", "https://docs.unity3d.com/Manual/Profiler.html", "Official Docs", "Unity Manual", "Intermediate", true, "Capture deep frame markers, GC.Alloc spikes, and physics fixed-step overruns.", VerifiedStamp),
        new("res-dbg-tracy", "debugging", null, "Tracy Real-Time Frame Profiler", "https://github.com/wolfpld/tracy", "Tool / Sandbox", "Bartosz Taudul", "Advanced", true, "Nanosecond-resolution remote telemetry profiler for C++, C#, Lua, and Vulkan/OpenGL.", VerifiedStamp),
        new("res-dbg-insights", "debugging", null, "Unreal Insights Telemetry Profiler", "https://dev.epicgames.com/documentation/en-us/unreal-engine/unreal-insights-in-unreal-engine", "Official Docs", "Epic Games", "Advanced", true, "Trace game-thread hitches, async asset streaming, shader compiles, and draw calls.", VerifiedStamp),
        new("res-dbg-renderdoc", "debugging", null, "RenderDoc GPU Frame Capture Debugger", "https://renderdoc.org/", "Tool / Sandbox", "Baldur Karlsson", "Intermediate", true, "Step draw calls pixel-by-pixel to catch wrong blend states, NaNs, or broken depth tests.", VerifiedStamp),
        new("res-dbg-determ", "debugging", null, "Floating Point Determinism Reference", "https://gafferongames.com/post/floating_point_determinism/", "Tutorial / Article", "Glenn Fiedler", "Advanced", true, "Why cross-CPU floats drift and how replays/lockstep keep simulations bit-consistent.", VerifiedStamp),
        new("res-dbg-wpt", "debugging", null, "Windows Performance Toolkit (WPA / ETW)", "https://learn.microsoft.com/en-us/windows-hardware/test/wpt/", "Tool / Sandbox", "Microsoft Learn", "Advanced", true, "Diagnose OS scheduler stutters, disk stalls, and driver frame drops on Windows.", VerifiedStamp),
        new("res-dbg-webperf", "debugging", null, "MDN Browser Frame & Memory Performance", "https://developer.mozilla.org/en-US/docs/Web/Performance", "Official Docs", "MDN Web Docs", "Intermediate", true, "Profile HTML5 Canvas frame drops, layout thrashing, and JS GC pauses in DevTools.", VerifiedStamp)
    ];

    public IReadOnlyList<CuratedResourceDto> GetAllResources()
        => AllResources;

    public IReadOnlyList<CuratedResourceDto> GetResourcesForArea(string areaKey)
    {
        var matches = AllResources
            .Where(r => string.Equals(r.AreaKey, areaKey, StringComparison.OrdinalIgnoreCase))
            .ToList();

        // Area pages show clean flagship slices (max 12) so Languages/Engines remain scannable,
        // while still showcasing every item's own dedicated resources on its Detail page.
        if (matches.Count > 12)
        {
            var distinctPerItem = matches
                .GroupBy(r => r.ItemSlug ?? r.Slug)
                .Select(g => g.First())
                .ToList();

            foreach (var extra in matches)
            {
                if (distinctPerItem.Count >= 10) break;
                if (distinctPerItem.All(x => x.Slug != extra.Slug))
                    distinctPerItem.Add(extra);
            }
            return distinctPerItem;
        }

        return matches;
    }

    public IReadOnlyList<CuratedResourceDto> GetResourcesForItem(string itemSlug, string fallbackAreaKey)
    {
        var itemMatches = AllResources
            .Where(r => string.Equals(r.ItemSlug, itemSlug, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (itemMatches.Count >= 5)
            return itemMatches;

        var seen = new HashSet<string>(itemMatches.Select(x => x.Slug), StringComparer.OrdinalIgnoreCase);
        foreach (var fallback in GetResourcesForArea(fallbackAreaKey))
        {
            if (seen.Add(fallback.Slug))
                itemMatches.Add(fallback);
            if (itemMatches.Count >= 8) break;
        }
        return itemMatches;
    }

    public AreaEnrichmentDto GetAreaEnrichment(string areaKey) => areaKey.ToLowerInvariant() switch
    {
        "languages" => new AreaEnrichmentDto(
            "languages",
            "Languages Mastery & Runtime Architecture",
            "Pick one primary gameplay language aligned with your target engine, then build command over memory layout, fixed-timestep math, and GPU shader essentials.",
            [
                "Choose a primary engine language first (GDScript/C# for Godot, C# for Unity/MonoGame, C++ for Unreal).",
                "Write a minimal 60fps movement + collision prototype before adopting large third-party frameworks.",
                "Separate pure simulation logic from engine wrappers so algorithms are unit-testable outside Play Mode.",
                "Profile allocations early using Stopwatch or built-in runtime counters before micro-optimizing."
            ],
            [
                "Allocating new Lists, strings, or lambdas every Update() tick and triggering frame-hitching GC pauses.",
                "Mixing variable frame delta directly into physics impulses instead of running fixed-timestep accumulation.",
                "Passing oversized structs by value in hot C#/C++ loops instead of using `in` / `const&` / `Span<T>`.",
                "Copying untyped script patterns blindly across languages with completely different ownership rules."
            ],
            [
                "Pre-allocate reusable scratch buffers and object pools during scene load, not mid-combat.",
                "Prefer flat value-type arrays (`struct[]` / packed arrays) over scattered heap-allocated class graphs.",
                "Enable static typing in GDScript (`var speed: float`) and compiler warnings (`TreatWarningsAsErrors` / `-Wall`).",
                "Batch string formatting strictly for cold debug UI—cache HUD strings on change events."
            ],
            [
                new("GC Allocation Spike", "Managed memory heap pressure causing stutter frames when temporary objects are collected.", "Avoid `new List<>()` or `$\\\"HP: {hp}\\\"` inside `Update()`."),
                new("RAII", "Resource Acquisition Is Initialization: C++ scope-based deterministic lifetime management.", "`std::unique_ptr<Mesh> mesh = std::make_unique<Mesh>();`"),
                new("Signal / Delegate", "Typed observer callback allowing decoupled modules to react without tight coupling.", "`signal died` / `event Action OnDied`"),
                new("Value Type vs Reference Type", "Inline stack/array storage (`struct`) vs heap-allocated pointer indirection (`class`).", "`readonly record struct HitInfo(...)`"),
                new("Zero-Copy Slice (`Span<T>`)", "Safe non-allocating view into contiguous stack or heap arrays.", "`ReadOnlySpan<byte> slice = buffer.AsSpan(0, len);`"),
                new("Shader Uniform", "Constant GPU parameter set per draw call or frame from CPU gameplay code.", "`uniform float u_flash_amount;`")
            ],
            [
                new("Beginner", "Syntax, Control Flow & Input Loop", "Master core types, functions, normalized movement vectors, and your target runtime's loop.", ["Build a normalized 8-way player mover.", "Separate read-only config fields from live state.", "Implement clamped delta time (`min(dt, 0.05)`)."]),
                new("Intermediate", "Allocation Discipline, Events & Tooling", "Write zero-GC hot paths, typed signals, object pools, and offline asset helper scripts.", ["Replace polling chains with typed events/signals.", "Implement an ObjectPool for projectiles/VFX.", "Profile 1,000 entities without frame drops."]),
                new("Advanced", "Memory Layout, Interop & Profiling", "Apply data-oriented contiguous arrays, SIMD intrinsics, custom shaders, and native bindings.", ["Convert hot physics arrays to SoA / Span passes.", "Write custom GPU post-process or SDF shaders.", "Audit cache misses with BenchmarkDotNet or Tracy."])
            ],
            [],
            [
                new("C# ReadOnlySpan Collision Filter", "CSharp", "EngineAgnostic", ".NET 10", "BroadphaseFilter.cs", "Zero-allocation stack span filter for nearest valid enemy within radius.",
                    "public static int FindNearestEnemy(ReadOnlySpan<System.Numerics.Vector2> positions, System.Numerics.Vector2 origin, float maxRadius)\n{\n    float bestDistSq = maxRadius * maxRadius;\n    int bestIdx = -1;\n    for (int i = 0; i < positions.Length; i++)\n    {\n        float distSq = System.Numerics.Vector2.DistanceSquared(origin, positions[i]);\n        if (distSq <= bestDistSq)\n        {\n            bestDistSq = distSq;\n            bestIdx = i;\n        }\n    }\n    return bestIdx;\n}")
            ],
            [
                new("Explore Engine Guides", "/learn/engines", "The Grail"),
                new("Browse Reusable Snippets", "/resources/snippets", "The Grail"),
                new("Launch Starter in Project Forge", "/resources/forge", "The Grail")
            ]),

        "engines" => new AreaEnrichmentDto(
            "engines",
            "Engine Architecture & Workflows",
            "Every game engine makes deliberate trade-offs between editor velocity, visual tooling, C++/C# control, and scene serialization format.",
            [
                "Commit clean project metadata early (Unity `.meta` files, Godot `.uid` files, Unreal `.uproject`).",
                "Verify your target export pipeline in Week 1—do not wait until the final sprint to build standalone binaries.",
                "Establish clear folder conventions by feature (`Features/Player/`) rather than dumping 200 scripts into `/Scripts`.",
                "Measure cold boot and frame time on mid-tier hardware regularly."
            ],
            [
                "Checking out massive `Library/` or `.godot/` import caches into Git—or forgetting `.meta` files.",
                "Running gameplay movement in render ticks (`Update`/`_process`) instead of fixed physics ticks.",
                "Tightly wiring HUD scripts to `FindObjectOfType` or brittle hardcoded tree paths (`../../../UI`).",
                "Ignoring Asset Reference lifetimes when dynamically switching levels cleanly."
            ],
            [
                "Cache component and child-node references once in initialization callbacks (`Awake` / `_ready` / `BeginPlay`).",
                "Set explicit physics collision layer bitmasks so bullets never test against decorations.",
                "Combine repeated static tiles/props into TileMaps, Atlases, or Instanced Static Meshes.",
                "Keep heavy C++/C# loops independent of scene-graph traversal where possible."
            ],
            [
                new("Scene Tree / Prefab", "Reusable hierarchical template bundling visuals, colliders, and behavior scripts.", "`PackedScene.instantiate()` / `Instantiate(prefab)`"),
                new("FixedUpdate / _physics_process", "Deterministic fixed-rate tick driving physics forces and kinematic queries.", "`void FixedUpdate()` / `func _physics_process(delta)`"),
                new("GUID / UID Reference", "Stable engine identifier preventing broken links when assets move folders.", "`.meta` (Unity) / `.uid` (Godot 4.4+)"),
                new("Signal / Dynamic Multicast Delegate", "Engine-native decoupled event hook editable in both code and inspector.", "`health_changed.emit(hp)`"),
                new("Sprite Atlas / Batching", "Packing sub-sprites onto one GPU texture to minimize expensive state switches.", "`SpriteSortMode.Texture`"),
                new("Substepping", "Splitting large physics deltas into safe fixed micro-steps to prevent wall tunneling.", "`MaxSubstepDeltaTime = 0.0166`")
            ],
            [
                new("Beginner", "Scene Lifecycle & Core Physics Body", "Learn nodes/components, input actions, colliders, and signal hooks.", ["Inspect Awake/Start vs _enter_tree/_ready.", "Configure clean input action maps.", "Ship a single playable graybox room."]),
                new("Intermediate", "Composable Prefabs, UI & Persistence", "Architect multi-scene levels, HUD state binding, ScriptableObjects/Resources, and saves.", ["Extract data configs to ScriptableObject / Resource.", "Implement scene transition manager.", "Export clean desktop builds."]),
                new("Advanced", "Custom Passes, Profiling & Native Modules", "Master SRP/Shader passes, frame telemetry, async streaming, and platform SDKs.", ["Instrument slow frames in Profiler / Insights.", "Implement object pooling & async level streaming.", "Set up CI export workflows."])
            ],
            [],
            [
                new("Godot 4 Typed Health Resource & Signal", "GDScript", "Godot", "Godot 4.3+", "damageable_component.gd", "Composable child node drop-in for enemies, crates, and players.",
                    "class_name DamageableComponent\nextends Node\nsignal damaged(amount: int, current_hp: int)\nsignal depleted\n\n@export var max_hp: int = 100\n@onready var hp: int = max_hp\n\nfunc apply_damage(amount: int) -> void:\n\tif amount <= 0 or hp <= 0:\n\t\treturn\n\thp = max(0, hp - amount)\n\tdamaged.emit(amount, hp)\n\tif hp == 0:\n\t\tdepleted.emit()")
            ],
            [
                new("Inspect Scene Blueprints", "/build/blueprints", "The Grail"),
                new("Generate Project Starter", "/resources/forge", "The Grail")
            ]),

        "graphics" => new AreaEnrichmentDto(
            "graphics",
            "Graphics Pipeline, Shaders & GPU Optimization",
            "Understand how vertices transform through MVP space into fragments, why batching rules CPU frame time, and how framebuffers power post-processing.",
            [
                "Install RenderDoc immediately—capturing 1 frame teaches more than guessing pipeline state for hours.",
                "Pack 2D sprites into power-of-two texture atlases (`2048x2048`) to maximize SpriteBatch / URP batching.",
                "Disable mipmaps and choose `Nearest/Point` filtering exclusively for crisp pixel art.",
                "Verify sRGB color conversion so dark gradients never wash out."
            ],
            [
                "Generating dozens of unique per-instance Material instances with tiny uniform changes, shattering batching.",
                "Writing nested dynamic loops or heavy branching inside fragment shaders on high-DPI displays.",
                "Rendering un-culled dynamic shadow casters for off-screen props.",
                "Mixing linear normal maps as sRGB textures, causing distorted specular highlights."
            ],
            [
                "Pass per-sprite flash/tint offsets via vertex color or texture UV channels to preserve a single draw call.",
                "Keep shadow-map cascades and post-process bloom passes at half/quarter resolution.",
                "Sort opaque geometry front-to-back where supported to leverage Early-Z rejection.",
                "Minimize fullscreen alpha overdraw—trim transparent margins cleanly from particle sheets."
            ],
            [
                new("Draw Call", "CPU command submitting geometry + shader + material state to the GPU command queue.", "`glDrawElements` / `SpriteBatch.End()`"),
                new("Texture Atlas", "Single large texture containing many packed sprites to draw in one batch.", "`UV = atlasOffset + localUV * tileSize`"),
                new("MVP Transform", "Concatenated Model -> View -> Projection matrix mapping local vertices to clip space.", "`gl_Position = uProj * uView * uModel * pos;`"),
                new("Fragment Shader", "Parallel GPU kernel computing pixel output color (`COLOR` / `FragColor`).", "`mix(tex.rgb, flashColor, flashAmt)`"),
                new("SDF (Signed Distance Field)", "Mathematical distance function giving resolution-independent crisp circles and UI shapes.", "`d = length(uv - 0.5) - radius;`"),
                new("Framebuffer (FBO / RenderTarget)", "Offscreen GPU color/depth buffer enabling integer pixel upscaling and bloom.", "`GraphicsDevice.SetRenderTarget(target)`")
            ],
            [
                new("Beginner", "Texture Filtering, Atlases & Simple Canvas/Shader Effects", "Master draw call batching, crisp pixel scaling, and hit-flash shaders.", ["Pack a UI/sprite atlas and inspect draw call counts.", "Build a 2D hit-flash shader.", "Render world to a low-res offscreen RenderTarget."]),
                new("Intermediate", "SDF Shapes, Dissolve Shaders & Lighting Spaces", "Understand tangent-space normals, Fresnel highlights, and UV distortion.", ["Author a resolution-independent SDF ring.", "Combine noise masks with dissolve edge glow.", "Capture and trace passes in RenderDoc."]),
                new("Advanced", "PBR Pipelines, Instancing & Custom Render Passes", "Implement hardware instancing, dual-Kawase bloom, and Vulkan/SRP passes.", ["Replace repeated meshes with GPU instancing.", "Optimize fragment ALU & texture cache locality.", "Build multi-pass post-processing composer."])
            ],
            [],
            [
                new("Screen-Space Vignette & Chromatic Impact", "GLSL", "Godot", "GLSL ES 3.0", "impact_vignette.gdshader", "Subtle impact feedback triggered alongside hitstop frames.",
                    "shader_type canvas_item;\nuniform sampler2D SCREEN_TEXTURE : hint_screen_texture, filter_linear_mipmap;\nuniform float intensity : hint_range(0.0, 1.0) = 0.0;\n\nvoid fragment() {\n    vec2 dir = UV - vec2(0.5);\n    float shift = intensity * 0.008 * length(dir);\n    float r = texture(SCREEN_TEXTURE, UV + dir * shift).r;\n    float g = texture(SCREEN_TEXTURE, UV).g;\n    float b = texture(SCREEN_TEXTURE, UV - dir * shift).b;\n    COLOR = vec4(r, g, b, 1.0);\n}")
            ],
            [
                new("GLSL Codex Reference", "/learn/languages/glsl", "The Grail"),
                new("Math & Vectors Guide", "/learn/math", "The Grail")
            ]),

        "math" => new AreaEnrichmentDto(
            "math",
            "Applied Game Math: Vectors, Matrices & Spatial Geometry",
            "Every jump arc, enemy vision cone, camera spring, and collision push-out rests on predictable 2D/3D vector and matrix identities.",
            [
                "Always guard against zero-length vectors before dividing by magnitude (`if lenSq > 1e-6f`).",
                "Draw world velocity arrows, look vectors, and overlap normals in debug mode—math bugs become obvious visually.",
                "Use exponential damping (`1 - MathF.Exp(-k * dt)`) instead of raw `Lerp(a, b, dt * speed)` for consistent 60Hz/144Hz curves.",
                "Work in squared distances (`DistanceSquared`) whenever comparing proximity inside inner loops."
            ],
            [
                "Dividing zero input vectors (`Vector2(0,0).Normalized()`) producing `NaN` that silently teleports transforms.",
                "Interpolating Euler angles past `±180°` wrap boundaries or pitching to `±90°` gimbal lock.",
                "Applying inconsistent coordinate handedness between Blender (`Z-Up`) and Unity (`Left-Handed Y-Up`) or Godot (`Right-Handed Y-Up`).",
                "Computing per-frame `sqrt` and trig `atan2` across thousands of particles."
            ],
            [
                "Compare `delta.LengthSquared() <= radius * radius` to eliminate `MathF.Sqrt` in AI sensors.",
                "Cache inverse matrices or world-basis axes rather than recomputing transforms on static props.",
                "Use integer/fixed-point remainders for crisp pixel-art platformer motion (`Celeste` style).",
                "Prefer `Quaternion.Lerp` + normalize (`Nlerp`) for fast rotational smoothing over expensive `Slerp`."
            ],
            [
                new("Dot Product", "Scalar measure of directional alignment: `1` same direction, `0` perpendicular, `-1` opposite.", "`dot(forward, toTarget) >= cos(halfFov)`"),
                new("Cross Product", "Computes perpendicular vector (3D) or signed area / winding orientation (2D perpendicular dot).", "`cross = ax * by - ay * bx`"),
                new("Exponential Damping", "Frame-rate independent continuous smoothing toward a target value.", "`lerp(cur, target, 1 - exp(-k * dt))`"),
                new("Minimum Translation Vector (MTV)", "Shortest push-out vector separating two overlapping convex shapes.", "`pos += mtvNormal * penetrationDepth`"),
                new("Unit Quaternion", "4D orientation unit `(x, y, z, w)` free from gimbal lock during 3D rotation.", "`Quaternion.Normalize(q)`"),
                new("Jump Gravity Derivation", "Solve initial jump velocity & gravity directly from designer `height` and `timeToApex`.", "`g = 2*h / (t*t); v0 = 2*h / t;`")
            ],
            [
                new("Beginner", "2D Vectors, Normalization & Trig Foundations", "Master vector addition, normalized movement, distance squared, and aim angles (`atan2`).", ["Normalize diagonal WASD input.", "Build an enemy FOV cone with dot product.", "Compute smooth projectile aim with atan2."]),
                new("Intermediate", "Matrices, Transforms, Interpolation & SAT Overlap", "Compose SRT matrices, frame-rate independent damping, and AABB/Circle overlap projection.", ["Derive jump gravity from desired apex height.", "Convert local muzzle offset to world coordinates.", "Implement exponential camera follow."]),
                new("Advanced", "Quaternions, Ray-Shape Intersections & Spatial Math", "Implement swept ray/capsule intersections, GJK/SAT polygon overlap, and splines.", ["Replace Euler aiming with Quaternion Slerp.", "Write continuous ray-vs-AABB hit detection.", "Build Bezier or Catmull-Rom spline paths."])
            ],
            [],
            [
                new("Designer-Driven Jump Gravity Calculator", "CSharp", "EngineAgnostic", ".NET 10", "JumpPhysicsMath.cs", "Compute exact jump impulse and upward/falling gravities directly from tiles & seconds.",
                    "public readonly record struct JumpConstants(float JumpVelocity, float RiseGravity, float FallGravity);\n\npublic static JumpConstants ComputeJump(float jumpHeight, float timeToApex, float fallMultiplier = 1.65f)\n{\n    float riseGravity = (2f * jumpHeight) / (timeToApex * timeToApex);\n    float jumpVelocity = riseGravity * timeToApex;\n    return new JumpConstants(jumpVelocity, riseGravity, riseGravity * fallMultiplier);\n}")
            ],
            [
                new("Play Collision Simulation", "/build/demos/collision-detection", "The Grail"),
                new("Explore Mechanics & Physics", "/build/mechanics", "The Grail")
            ]),

        "architecture" => new AreaEnrichmentDto(
            "architecture",
            "Simulation Architecture, Timesteps & Save Pipelines",
            "Clean architecture ensures physics runs deterministically, save slots survive sudden crashes, and UI never couples directly into gameplay simulation.",
            [
                "Isolate pure state updates in fixed steps (`1/60s`) separate from interpolated frame rendering.",
                "Use an explicit version integer inside every save file from Day 1 (`{\"version\": 1, ...}`).",
                "Communicate upward from child systems via typed events/signals; push commands downward explicitly.",
                "Draw clear boundaries around audio, UI, save I/O, and gameplay logic."
            ],
            [
                "Connecting static Singletons everywhere until test scenes cannot run standalone.",
                "Forgetting to unsubscribe listeners on scene unload, leaking dead object graphs across restarts.",
                "Serializing engine objects directly so renaming one internal class corrupts existing player saves.",
                "Integrating physics over unclamped `frameDelta`, causing wall-tunneling when alt-tabbed."
            ],
            [
                "Keep combat simulation entities independent of scene-graph transform allocations when counting 500+ units.",
                "Write save payloads via temp-file swap (`save.tmp` -> `File.Move`) off the critical render path.",
                "Run background pathfinding/procedural generation asynchronously with immutable snapshots.",
                "Use flat dense IDs instead of expensive string dictionary lookups inside tight loops."
            ],
            [
                new("Fixed Timestep Accumulator", "Accumulates clamped frame delta and steps physics in deterministic constant intervals.", "`while (acc >= FixedDt) { Step(FixedDt); acc -= FixedDt; }`"),
                new("Save Schema Migration", "Explicit version-stamped DTO upgrader safely translating v1 saves into v2 schemas.", "`if (dto.Version == 1) dto = MigrateV1ToV2(dto);`"),
                new("Archetype / Sparse-Set ECS", "Data-oriented tables grouping active component tuples contiguously for L1 cache speed.", "`world.Query<Position, Velocity>()`"),
                new("Pushdown State Stack", "Allows menus, dialogs, and cutscenes to overlay cleanly atop active gameplay state.", "`stack.Push(PauseState);`"),
                new("Atomic Write", "Staging disk writes in a temporary file and atomically replacing target saves.", "`File.Move(tmpPath, finalPath, overwrite: true)`"),
                new("Deterministic PRNG Seed", "Explicit seeded pseudo-random generator instance passed rather than global `Random.Shared`.", "`var rng = new Random(levelSeed);`")
            ],
            [
                new("Beginner", "Game Loop & Single-Responsibility Nodes", "Separate input capture, fixed simulation ticks, and render hooks cleanly.", ["Build an isolated FixedStep accumulator.", "Keep HUD reactive to player events only.", "Establish clean folder feature boundaries."]),
                new("Intermediate", "Typed Event Channels, Scene Loading & Crash-Safe Saves", "Design persistent game states, audio buses, async transitions, and versioned save DTOs.", ["Write versioned JSON save/load with temp swap.", "Extract data configs out of scripts.", "Manage clean scene teardown / unsubscription."]),
                new("Advanced", "Data-Oriented Systems, Determinism & Client-Server", "Scale to thousands of entities with ECS or implement deterministic replay/netcode loops.", ["Move crowd simulation to chunked SoA arrays.", "Hash tick snapshots to audit determinism.", "Architect client-predicted input buffers."])
            ],
            [],
            [
                new("Clean Input Buffer Queue for Fixed Steps", "CSharp", "EngineAgnostic", ".NET 10", "ActionBuffer.cs", "Bridges variable-rate Update() keypresses cleanly into FixedUpdate() physics ticks.",
                    "public sealed class ActionBuffer\n{\n    private float _remainingSeconds;\n    public void QueuePress(float windowSeconds = 0.12f) => _remainingSeconds = windowSeconds;\n    public void Tick(float fixedDt) => _remainingSeconds = MathF.Max(0f, _remainingSeconds - fixedDt);\n    public bool ConsumeIfBuffered()\n    {\n        if (_remainingSeconds <= 0f) return false;\n        _remainingSeconds = 0f;\n        return true;\n    }\n}")
            ],
            [
                new("Read Design Patterns", "/resources/patterns", "The Grail"),
                new("Inspect Blueprint Trees", "/build/blueprints", "The Grail")
            ]),

        "mechanics" => new AreaEnrichmentDto(
            "mechanics",
            "Gameplay Mechanics Design & Game Feel",
            "Great movement and combat come from invisible forgiveness rules—coyote time, jump buffering, hitstop frames, and readable telegraph windups.",
            [
                "Start every mechanic with a single-purpose playable graybox test room.",
                "Expose designer-friendly parameters (`CoyoteSeconds`, `JumpBufferSeconds`, `ApexThreshold`) explicitly.",
                "Render gizmos for hitboxes, hurtboxes, floor checks, and vision cones during active iteration.",
                "Add subtle squash/stretch, sound cues, and camera micro-impulse after core feel locks in."
            ],
            [
                "Testing jump height purely by trial-and-error gravity tweaks instead of height + time-to-apex formulas.",
                "Canceling jump upward momentum linearly instead of cutting vertical speed on early button release.",
                "Sharing identical collision layers between player pickups, environment blocks, and enemy attacks.",
                "Packing movement, weapon combat, dialogue, and inventory into a single 900-line Player file."
            ],
            [
                "Cache ground/wall raycast results once per physics step rather than querying across 4 child scripts.",
                "Pool short-lived combat projectiles, dust puffs, and damage popups instead of runtime spawning.",
                "Trigger enemy AI vision checks on staggered intervals (`0.1s`) rather than every tick."
            ],
            [
                new("Coyote Time", "Brief grace window (`~100ms`) allowing jumps shortly after stepping off a ledge.", "`if (coyoteTimer > 0f) AllowJump();`"),
                new("Jump Buffering", "Remembering jump presses `~120ms` before touchdown so landing feels instant.", "`if (isGrounded && jumpBuffer > 0f) Jump();`"),
                new("Apex Anti-Gravity", "Reducing gravity near vertical velocity `~0` to increase jump peak precision.", "`if (MathF.Abs(vy) < apexThresh) g *= 0.5f;`"),
                new("Hitbox / Hurtbox", "Separate Area layers defining active attack strikes vs vulnerable damage targets.", "`Layer = Hurtbox, Mask = EnemyHitbox`"),
                new("Invulnerability Frames (iFrames)", "Cooldown timer discarding duplicate damage hits after taking knockback.", "`if (iFrameTimer > 0f) return;`"),
                new("Hitstop", "Brief `30–70ms` freeze on heavy impacts emphasizing attack weight.", "`Engine.time_scale = 0.05` / local timer")
            ],
            [
                new("Beginner", "Core Locomotion & Forgiveness Timers", "Implement responsive 2D/3D movement with normalization, coyote time, and buffering.", ["Build 8-way normalized mover + wall slide.", "Add coyote time & jump buffer timers.", "Tune variable-height jump cut."]),
                new("Intermediate", "Combat Loops, State Machines & AI Patrol/Chase", "Combine hitboxes, iFrames, projectile pools, and state-driven AI behaviors.", ["Build Player FSM (`Idle/Move/Jump/Dash`).", "Wire Health + Knockback + iFrames.", "Add enemy Patrol/Chase/Attack transitions."]),
                new("Advanced", "Feel Tuning, Input Buffering & Systemic Combos", "Layer corner-correction, hitstop, squash/stretch, and buffered attack chains cleanly.", ["Implement corner-nudge ledge clearance.", "Add live gizmos & telemetry logging.", "Playtest edge cases against GMTK benchmarks."])
            ],
            [],
            [
                new("Godot 4 Variable Jump Cut & Apex Gravity", "GDScript", "Godot", "Godot 4.3+", "crisp_jump.gd", "Drop into any CharacterBody2D platformer script.",
                    "func apply_vertical_feel(delta: float, base_gravity: float) -> void:\n\tvar grav := base_gravity\n\tif absf(velocity.y) < 40.0:\n\t\tgrav *= 0.55 # Hang nicely at jump apex\n\telif velocity.y > 0.0:\n\t\tgrav *= 1.45 # Snappier descent\n\tif Input.is_action_just_released(\"jump\") and velocity.y < 0.0:\n\t\tvelocity.y *= 0.48\n\tvelocity.y = minf(velocity.y + grav * delta, 900.0)")
            ],
            [
                new("Test Live Platformer Sandbox", "/build/demos/platformer-controller", "The Grail"),
                new("Explore Player Blueprints", "/build/blueprints", "The Grail")
            ]),

        "blueprints" => new AreaEnrichmentDto(
            "blueprints",
            "Composable Scene & Prefab Blueprints",
            "Well-structured node and prefab hierarchies keep physics colliders, visuals, audio emitters, and timers cleanly isolated and reusable across scenes.",
            [
                "Keep the physics collider root (`CharacterBody2D` / `Rigidbody2D`) as the clean parent transform.",
                "Place sprites/meshes under a visual child node so squash-and-stretch never skews physics shapes.",
                "Prefer explicit child nodes (`CoyoteTimer`, `HitboxArea`, `MuzzleMarker`) visible right inside the hierarchy.",
                "Communicate from child nodes to parents via signals/events, never upward relative path lookups."
            ],
            [
                "Scaling parent collision shapes during flip or squash animations instead of flipping the child sprite node.",
                "Calling `get_node(\"../../Player/Inventory\")` which shatters the moment UI moves.",
                "Nesting 5+ rigidbodies on top of each other without disabling conflicting collision pairs.",
                "Attaching 10 scripts to the single root node instead of clean focused components."
            ],
            [
                "Disable `process` / `Tick` on child state nodes that are not currently active.",
                "Keep static background props inside dedicated frozen hierarchy containers for batch culling.",
                "Pool reused bullet and enemy scenes rather than calling `Instantiate` recursively on deep hierarchies."
            ],
            [
                new("Visual Child Node", "Separates `Sprite2D` / `MeshInstance3D` scale and rotation from root physics bounds.", "`visual_root.scale = Vector2(squash, stretch)`"),
                new("Marker / Socket Transform", "Empty transform pinpointing exact projectile spawn or camera target coordinates.", "`muzzle_marker.global_position`"),
                new("Child Component Node", "Single-purpose script (`HealthComponent`, `Hurtbox`) reusable on any entity.", "`@export var health: HealthComponent`"),
                new("Prefab Variant", "Inherited asset overriding only mesh/material/stats while syncing base logic.", "Base `Enemy.prefab` -> `RangedEnemy.prefab`"),
                new("Signals Up, Calls Down", "Root orchestrator invokes children explicitly; children emit signals upward.", "`hurtbox.hit.connect(_on_hit)`"),
                new("CanvasLayer / Screen Space", "Isolated 2D HUD root immune to world camera zoom and screen shake.", "`CanvasLayer (layer = 10)`")
            ],
            [
                new("Beginner", "Root Physics vs Child Visual Separation", "Inspect why sprites, colliders, and markers sit on distinct sibling nodes.", ["Separate Sprite/Mesh from Collider root.", "Add Muzzle/GroundCheck Marker nodes.", "Configure explicit HUD CanvasLayer."]),
                new("Intermediate", "Reusable Health, Hurtbox & AI Components", "Compose modular enemy and weapon prefabs out of plug-and-play sub-components.", ["Extract HealthComponent + Hurtbox.", "Create inherited Enemy Prefab Variants.", "Inspect Inspector metadata contracts."]),
                new("Advanced", "Data-Driven Composition & Async Streaming Prefabs", "Pair ScriptableObjects / Godot Resources with pooled scene factories.", ["Inject Config resources per variant.", "Pre-warm scene pools on level load.", "Audit hierarchy transform cost."])
            ],
            [],
            [
                new("Godot Safe Sibling/Child Signal Wiring", "GDScript", "Godot", "Godot 4.3+", "blueprint_root.gd", "Demonstrates clean downward orchestration and upward child signals.",
                    "extends CharacterBody2D\n@onready var health_box: Node = $HealthComponent\n@onready var visuals: Node2D = $VisualRoot\n\nfunc _ready() -> void:\n\thealth_box.damaged.connect(_on_damaged)\n\nfunc _on_damaged(_amount: int, remaining: int) -> void:\n\tvisuals.modulate = Color(1.4, 0.4, 0.4)\n\tif remaining == 0:\n\t\tqueue_free()")
            ],
            [
                new("Compare With Mechanics Guides", "/build/mechanics", "The Grail"),
                new("Download Full Scene Starters", "/resources/forge", "The Grail")
            ]),

        "demos" => new AreaEnrichmentDto(
            "demos",
            "Interactive Physics & Simulation Sandboxes",
            "Live HTML5 Canvas simulations let you feel how parameter shifts—gravity, air drag, lookahead smoothing, and FOV cones—transform gameplay instantaneously.",
            [
                "Test one parameter change at a time in the live slider dock before porting numbers into your engine.",
                "Compare feel at extreme settings (e.g., high gravity vs floaty jump) to internalize trade-offs fast.",
                "Watch live debug overlays (velocities, states, normals) while testing corner cases.",
                "Keep your simulation step clamped (`Math.min(dt, 0.05)`) in custom browser prototypes."
            ],
            [
                "Copying browser demo pixel speeds directly into Unity meters/sec without unit scaling.",
                "Evaluating movement feel on one 60Hz monitor without verifying behavior at simulated slow frames.",
                "Ignoring diagonal speed growth when writing quick test loops."
            ],
            [
                "Reuse canvas path styles and minimize `ctx.save()`/`restore()` churn in dense demos.",
                "Draw grid lines in one batched path (`beginPath()` -> loop -> one `stroke()`)."
            ],
            [
                new("Unit Scale Ratio", "Translating pixels/sec (`320 px/s`) cleanly into engine meters (`6.5 m/s` at 48px/m).", "`engineSpeed = canvasPxPerSec / pixelsPerUnit`"),
                new("HiDPI Canvas Scaling", "Multiplying canvas backing bitmap by `devicePixelRatio` for razor-sharp retina lines.", "`canvas.width = clientWidth * dpr`"),
                new("Phase Portrait", "Real-time vector overlay showing direction, acceleration, and state switches visually.", "`ctx.lineTo(x + vx * 0.2, y + vy * 0.2)`"),
                new("Spring Lookahead", "Offsetting camera focus ahead of velocity so fast movers see upcoming hazards.", "`targetCam = player + vel * lookAhead`"),
                new("Broadphase Grid", "Coarse spatial hash filtering nearby dynamic shapes before narrowphase checks.", "`cellKey = (x >> 6, y >> 6)`")
            ],
            [
                new("Beginner", "Interactive Parameter Intuition", "Play all 5 sandboxes and tweak each slider to learn movement and collision feel.", ["Test coyote time vs zero grace in Platformer.", "Inspect diagonal normalization in Top-Down.", "Watch FSM transitions lock/unlock actions."]),
                new("Intermediate", "Translating Sandbox Constants Into Engine Units", "Convert pixel-per-second presets into clean engine units (`m/s` or `tile/s`).", ["Define clear Pixels-Per-Unit scale.", "Apply damping formula inside your engine.", "Re-verify identical apex timings."]),
                new("Advanced", "Extending Simulations & Debug Visualizers", "Replicate vector overlays and telemetry HUDs directly inside engine debug builds.", ["Build in-engine parameter tweak overlay.", "Add deterministic input playback tester.", "Profile draw-call efficiency."])
            ],
            [],
            [
                new("Canvas Fixed-Grid Batching Pattern", "JavaScript", "HTML5Canvas", "ES2022+", "grid_overlay.js", "Batches dozens of background grid lines into a single Canvas stroke call.",
                    "export function drawGrid(ctx, width, height, step = 32) {\n    ctx.beginPath();\n    for (let x = 0; x <= width; x += step) { ctx.moveTo(x, 0); ctx.lineTo(x, height); }\n    for (let y = 0; y <= height; y += step) { ctx.moveTo(0, y); ctx.lineTo(width, y); }\n    ctx.strokeStyle = \"rgba(255,255,255,0.06)\";\n    ctx.lineWidth = 1;\n    ctx.stroke();\n}")
            ],
            [
                new("Read Mechanics Deep Dives", "/build/mechanics", "The Grail"),
                new("Copy Production Snippets", "/resources/snippets", "The Grail")
            ]),

        "forge" => new AreaEnrichmentDto(
            "forge",
            "Project Forge — Verified Starter Repositories",
            "Generate pre-wired, sanitized `.zip` game starters containing clean folder layouts, input configurations, MIT licensing, and engine metadata.",
            [
                "Choose an alphanumeric project name without Windows/macOS reserved device keywords (`CON`, `NUL`, etc.).",
                "Extract the archive into an empty folder before opening in Godot, Unity Hub, Unreal, or `.NET` CLI.",
                "Inspect `README.md` inside the generated archive for exact first-run scene/input bindings.",
                "Initialize `git init` with the matching engine `.gitignore` right after extracting."
            ],
            [
                "Extracting a ZIP directly into a synced cloud folder (`OneDrive` / `Dropbox`) while compiling builds.",
                "Deleting Unity `.meta` files manually, breaking script-to-prefab GUID references.",
                "Skipping `dotnet restore` or C++ toolchain installation before opening Unreal/MonoGame starters."
            ],
            [
                "All starter templates run lean sample scenes free from multi-megabyte bloat assets.",
                "Starter controllers avoid per-frame allocations and pre-wire fixed physics ticks."
            ],
            [
                new("Assembly Definition (`.asmdef`)", "Unity C# compilation boundary speeding up incremental recompile iterations.", "`{\"name\": \"Game.Player\"}`"),
                new("`.uproject` + `.Build.cs`", "Unreal JSON manifest and C# module dependency rules generated for VS/Rider.", "`PublicDependencyModuleNames.AddRange(...)`"),
                new("DesktopGL Backend", "Cross-platform OpenGL/SDL MonoGame runtime deploying identically across OS targets.", "`MonoGame.Framework.DesktopGL`"),
                new("Sanitized Zip Archive", "Zip archive guarding against zip-slip paths and reserved Windows filenames.", "`GrailForgeService`")
            ],
            [
                new("Beginner", "Generate, Extract & Launch Your Starter", "Pick your engine starter, verify build health, and explore the entry scene.", ["Generate a starter zip via Project Forge.", "Follow the 3-step How To Run instructions.", "Verify player movement runs at full speed."]),
                new("Intermediate", "Clean Git Setup & Feature Expansion", "Add `.gitignore`, Git LFS, and second scene/enemy modules cleanly.", ["Initialize Git + engine `.gitignore`.", "Add one HUD element via signal/event.", "Export a standalone desktop build."]),
                new("Advanced", "Headless CI Tests & Automated Builds", "Plug starter `.csproj`/Godot scenes into automated test and export pipelines.", ["Add unit tests for movement/math modules.", "Wire GameCI export action.", "Automate checksummed release builds."])
            ],
            [],
            [],
            [
                new("Review Engine Guides", "/learn/engines", "The Grail"),
                new("Browse Blueprint Hierarchies", "/build/blueprints", "The Grail")
            ]),

        "snippets" => new AreaEnrichmentDto(
            "snippets",
            "Production Code Snippets Library",
            "Drop-in, allocation-conscious utilities ready for immediate copy into Unity, Godot, MonoGame, Lua, or C++ modules.",
            [
                "Read each snippet's Setup Notes header before pasting into your project namespace or autoload.",
                "Keep shared helpers static and stateless where possible so any scene can test them cleanly.",
                "Verify coordinate-system signs (`+Y up` in Unity vs `+Y down` in Godot 2D / Canvas) after porting."
            ],
            [
                "Copying 2D pixel formulas straight into a Unity 3D world-meter script without scaling speed.",
                "Forgetting to update layer masks or return pooled projectiles back to your pool on level unload."
            ],
            [
                "Prefer struct keys, stack allocations, and pre-sized arrays over LINQ queries inside frame loops.",
                "Replace expensive repeated `MathF.Sqrt` checks with squared-radius comparisons."
            ],
            [
                new("Bitmask Layer Check", "Instant O(1) bitwise test checking whether an entity layer matches an attack mask.", "`(targetMask & (1 << entityLayer)) != 0`"),
                new("Object Pool Rent / Return", "Reuses pre-warmed memory slots cleanly instead of runtime spawning & destroying.", "`var item = pool.Rent(); ... pool.Return(item);`"),
                new("Accumulator Tick", "Executes exact constant physics steps independent of monitor refresh rates.", "`while (acc >= FixedDt) { Step(FixedDt); acc -= FixedDt; }`"),
                new("Spatial Hash Key", "Packs `(cellX, cellY)` integer grid cell coordinates into one compact lookup key.", "`int key = (cx * 73856093) ^ (cy * 19349663);`")
            ],
            [
                new("Beginner", "Copy, Namespace & Test Helpers", "Integrate coyote timers, damping, and normalized vector utilities into player scripts.", ["Drop Frame-Rate Independent Damping into Camera.", "Add JumpBuffer + CoyoteTimer to controller.", "Test normalized input diagonal speed."]),
                new("Intermediate", "Pools, Bitmasks & Timestep Loops", "Eliminate GC spikes and tunneling via pools, bitmasks, and accumulators.", ["Replace projectile Destroy() with SimplePool.", "Filter AI hits via bitmasks.", "Drive physics from SimulationLoop."]),
                new("Advanced", "Spatial Partitioning & Zero-Alloc Pipelines", "Speed up large crowds and collision queries using spatial hashes and `Span<T>`.", ["Adopt SpatialGrid2D for 500+ bullets.", "Pass ReadOnlySpan buffers to neighbor scans.", "Benchmark allocations per tick."])
            ],
            [],
            [],
            [
                new("Browse Design Patterns", "/resources/patterns", "The Grail"),
                new("Check Debugging Runbooks", "/resources/debugging", "The Grail")
            ]),

        "patterns" => new AreaEnrichmentDto(
            "patterns",
            "Game Design Patterns & Anti-Patterns",
            "Proven structural recipes that tame complex state machines, cross-system communication, and runtime memory churn as your project scales.",
            [
                "Reach for the simplest pattern first: clean callbacks before full Event Buses, simple pools before custom arenas.",
                "Enforce explicit lifecycle symmetry: every `Subscribe` must pair with `Unsubscribe`.",
                "Use State classes or child nodes cleanly once an entity tracks more than 3 interdependent mode booleans."
            ],
            [
                "Over-engineering Event Buses + Dependency Injection + ECS for a 2-week game jam prototype.",
                "Turning Singleton managers (`GameManager.Instance`) into a global dumping ground of unrelated fields.",
                "Returning pooled entities with leftover velocity, glowing flash shaders, or active timer callbacks."
            ],
            [
                "Keep pooled objects value-reset (`ResetState()`) in one explicit method on return.",
                "Emit `readonly struct` payloads over hot C# events to prevent boxing allocations.",
                "Pack spatial grids into fixed array buckets rather than allocating new Lists per grid cell per frame."
            ],
            [
                new("Observer / Signal", "Publishes gameplay facts cleanly without requiring sender to hold receiver references.", "`OnHealthChanged?.Invoke(hp, max)`"),
                new("Object Pool", "Maintains a pre-allocated free-stack avoiding Instantiate/Destroy frame hitches.", "`pool.Rent()` / `pool.Return(obj)`"),
                new("Finite State Machine", "Restricts active transitions so incompatible movement states cannot overlap.", "`fsm.TransitionTo(dashState)`"),
                new("Command Pattern", "Decouples raw input hardware from gameplay actions for rebinding & replays.", "`interface ICommand { void Execute(); }`"),
                new("Spatial Partition", "Buckets entities into spatial cells/quadtrees so collision queries run locally.", "`grid.QueryRadius(pos, r)`"),
                new("Component Composition", "Builds diverse characters from interchangeable focused capability modules.", "`Player = Motor + Health + Interactor`")
            ],
            [
                new("Beginner", "State Machines & Observer Signals", "Untangle boolean flag soup and direct HUD coupling from Player scripts.", ["Refactor Jump/Idle/Run flags into FSM.", "Replace HUD.SetHp calls with events/signals."]),
                new("Intermediate", "Command Input, Pooling & Service Boundaries", "Add input rebinding, zero-GC bullet pools, and clean decoupled dependencies.", ["Add ObjectPool for projectiles & sparks.", "Encapsulate actions into Commands.", "Unsubscribe every signal cleanly."]),
                new("Advanced", "Data Locality & Spatial Partitioning", "Optimize 1,000+ moving entities cleanly with spatial hashes and contiguous structs.", ["Replace O(N^2) checks with SpatialGrid.", "Separate hot SoA buffers from visuals."])
            ],
            [],
            [],
            [
                new("Apply in Mechanics Guides", "/build/mechanics", "The Grail"),
                new("View Architecture Fundamentals", "/learn/architecture", "The Grail")
            ]),

        _ => new AreaEnrichmentDto(
            "debugging",
            "Systematic Debugging, Profiling & Diagnostics",
            "Stop guessing why frames hitch, cameras jitter, or bullets clip through walls—match exact symptoms to verified root causes and deterministic fixes.",
            [
                "Always reproduce bugs cleanly with fixed seeds, recorded input logs, or a minimal test scene.",
                "Check FixedUpdate vs Update mismatch FIRST whenever movement or camera motion stutters.",
                "Draw live physics shapes, raycasts, and velocity gizmos right in the viewport.",
                "Profile before optimizing: inspect P99 frame time spikes and GC allocation counts."
            ],
            [
                "Debugging race conditions with random print statements rather than frame-stamped state transition logs.",
                "Optimizing cold startup menus when real gameplay hitches come from un-pooled particle spawns or GC.",
                "Ignoring compiler/editor warnings about missing node paths or unnormalized zero vectors."
            ],
            [
                "Guard verbose debug string logging behind conditional compilation (`#if DEBUG` / `OS.is_debug_build()`).",
                "Capture RenderDoc or Unity Profiler traces during intense combat—idle frames hide real bottlenecks."
            ],
            [
                new("Spiral of Death", "Variable frame drops feeding larger accumulators into physics until FPS locks near zero.", "`frameDt = Math.Min(rawDt, 0.25f)`"),
                new("Tunneling", "Fast projectile stepping past thin wall colliders within one discrete delta step.", "Use raycast sweep `[pos, pos + vel*dt]`"),
                new("Camera Stutter", "Player moves on fixed 50/60Hz ticks while camera renders at raw 144Hz un-interpolated.", "Interpolate visual mesh (`alpha`)"),
                new("P99 Frame Time", "Worst 1% frame spike (e.g. `42ms` hitch) ruining perceived smoothness even at high average FPS.", "Audit shader warmups & GC.Alloc"),
                new("Transform Scale Skew", "Non-uniform parent scaling breaking normal vectors and Box2D/Physics2D colliders.", "Keep collider root scale `(1,1,1)`"),
                new("Floating-Point Drift", "Accuracy loss accumulating far from origin (`>10,000 units`) causing jittery meshes.", "Origin-shift world or keep units local")
            ],
            [
                new("Beginner", "Visual Gizmos & Reproduction Discipline", "Learn collider overlays, velocity lines, and clean minimal repro scenes.", ["Enable Visible Collision Shapes.", "Log `[Frame] OldState -> NewState` cleanly.", "Clamp dt & normalize diagonals."]),
                new("Intermediate", "Profiler Traces & RenderDoc Frame Captures", "Track GC spikes, draw calls, shader compiles, and physics step overruns.", ["Read Unity Profiler / Godot Monitors.", "Inspect draw calls in RenderDoc.", "Spot un-batched materials."]),
                new("Advanced", "Determinism Audits & Telemetry Tooling", "Catch replay divergence, multi-thread stalls, and driver hitches with Tracy & checksums.", ["Instrument C#/C++ functions with Tracy.", "Compare per-tick state hashes across runs.", "Eliminate cross-CPU non-determinism."])
            ],
            [
                new("Camera vibrates / jitters on 120Hz or 144Hz monitors", "Player body moves inside FixedUpdate/50-60Hz while Camera follows raw Rigidbody position during 144Hz Update().", "Interpolate rendered child sprite/mesh between previous & current physics poses, or turn on Rigidbody interpolation.", "Unity / Godot / MonoGame"),
                new("Fast bullets pass cleanly through thin walls", "Discrete tick moves projectile past the entire wall thickness between frame N and frame N+1.", "Cast a ray/swept segment from `prevPos` to `prevPos + vel * dt` before advancing transform; clamp velocity.", "2D & 3D Physics"),
                new("Diagonal movement feels ~41% faster than cardinal motion", "Combining `x = 1` and `y = 1` gives magnitude `sqrt(2) = 1.414` without vector normalization.", "Call `.normalized` / `Vector2.Normalize()` only when `lengthSquared > 1e-6f`.", "Input & Locomotion"),
                new("Regular 30–60ms hitch every few seconds during combat", "Heap allocations (`new List`, string concatenation, `Instantiate/Destroy`) forcing Gen2 GC collections.", "Pool projectiles, particles, and UI popups; eliminate per-frame LINQ and string interpolation.", "C# / GDScript / JS"),
                new("Player gets stuck or fails jumps near platform edges", "Missing Coyote Time (`~0.1s` ledge grace) and Jump Buffer (`~0.12s` pre-landing memory), plus sharp square hitbox corners.", "Use rounded capsule colliders, `0.10s` coyote timer, and `0.12s` jump input buffer.", "Platformers"),
                new("Scene reload crashes with null object / disposed reference", "Global EventBus / Signal listener still points to an unloaded scene node.", "Unsubscribe all external events inside `OnDisable()` / `OnDestroy()` / `_exit_tree()`.", "Events & Signals"),
                new("FPS collapses from 120 to 20 when 300 sprites enter screen", "Each sprite uses a unique Material instance or un-packed individual PNG breaking draw-call batching.", "Pack sprites into a single Texture Atlas and pass tint/flash via vertex colors or shared shader params.", "Graphics & Batching"),
                new("Two identical replay runs diverge mid-match", "Unordered Dictionary iteration, reading global `Random` inside render hooks, or un-clamped variable delta.", "Step strictly on fixed ticks, sort entities by numeric ID before iteration, and pass explicit seeded RNG.", "Determinism & Netcode")
            ],
            [],
            [
                new("Read Physics & Architecture Essentials", "/learn/architecture", "The Grail"),
                new("Inspect Snippet Anti-Tunneling Fixes", "/resources/snippets", "The Grail")
            ])
    };

    public IReadOnlyList<LearningPathStageDto> GetItemLearningPath(string itemSlug, string fallbackAreaKey)
        => itemSlug.ToLowerInvariant() switch
        {
            "csharp" =>
            [
                new("Beginner", "Syntax, Value Structs & Safe Collections", "Build clean .NET types, normalized Vector2/3 math, and readable switch expressions.", ["Write a clean PlayerConfig `readonly record struct`.", "Replace `FindObjectOfType` with direct serialized refs.", "Handle division-by-zero safely before normalizing."]),
                new("Intermediate", "Zero-Allocation Loops, Events & Pooling", "Keep Update/FixedUpdate GC-free with events, `Queue`/`Stack` pools, and cached strings.", ["Build a reusable `SimplePool<T>` for bullets.", "Publish combat events via typed `Action<T>` cleanly.", "Measure 0 B/frame in BenchmarkDotNet."]),
                new("Advanced", "`Span<T>`, SIMD `System.Numerics` & SoA", "Maximize CPU cache performance for large simulations across MonoGame & Godot C#.", ["Slice buffers using `ReadOnlySpan<T>`.", "Replace heap entity lists with contiguous structs.", "Audit Gen0/Gen1 collections via `dotnet-counters`."])
            ],
            "cpp" =>
            [
                new("Beginner", "Ownership, References, Vectors & Headers", "Master `const&`, `std::vector`, cleanly split `.h`/`.cpp`, and `glm` / `FVector` math.", ["Use `reserve()` on `std::vector` containers.", "Prefer pass-by-`const&` over accidental copies.", "Eliminate raw `new`/`delete` pairs cleanly."]),
                new("Intermediate", "RAII Smart Pointers, `std::span` & UE Reflections", "Combine deterministic lifetime guarantees with Unreal `UCLASS`/`UPROPERTY` gameplay systems.", ["Use `std::unique_ptr` and move semantics cleanly.", "Avoid circular `shared_ptr` ownership leaks.", "Annotate `UPROPERTY` pointers in Unreal cleanly."]),
                new("Advanced", "Data-Oriented Design, Cache Lines & Tracy", "Eliminate virtual dispatch churn via contiguous SoA arrays, `EnTT`/`Flecs`, and Tracy zones.", ["Convert hot loops to contiguous sparse sets.", "Instrument sub-systems with Tracy markers.", "Inspect assembly alignment & SIMD vectorization."])
            ],
            "gdscript" =>
            [
                new("Beginner", "Typed Variables, `@export` & Scene Tree Signals", "Write predictable scripts on `CharacterBody2D`, export tuning variables, and connect signals.", ["Add explicit type annotations (`var hp: int = 100`).", "Remember `move_and_slide()` multiplies `delta` internally.", "Wire child `Area2D` signals cleanly in `_ready()`."]),
                new("Intermediate", "Custom `Resource` Configs & `class_name` Components", "Share weapon/enemy tuning via `.tres` Resource files and modular component nodes.", ["Define reusable `class_name HealthComponent` nodes.", "Use `Callable` lambdas and typed `Array[Node]`.", "Isolate persistent save stores under `user://`."]),
                new("Advanced", "Static Typing Optimization, Servers & C# Hybrid", "Leverage GDScript typed VM paths, `RenderingServer`/`PhysicsServer2D` RIDs, and profiling.", ["Audit Godot Script Profiler hot paths.", "Batch 1,000+ bullets via PhysicsServer2D RIDs.", "Offload tight math algorithms cleanly when profiled."])
            ],
            "lua" =>
            [
                new("Beginner", "Local Scope, Tables & LÖVE Loop", "Avoid global lookup leaks by binding `local`, structuring modules, and implementing `love.update(dt)`.", ["Declare every helper/module reference `local`.", "Normalize diagonal axes before applying speed.", "Organize modules returning clean tables."]),
                new("Intermediate", "Metatables, Reusable Pools & Coroutines", "Build clean prototype objects, pause-aware coroutine sequences, and object recycling pools.", ["Build reusable Entity prototypes via `__index`.", "Reuse bullet tables (`active = false`) cleanly.", "Script cutscenes cleanly with Lua coroutines."]),
                new("Advanced", "LuaJIT Trace Purity & C FFI Interop", "Prevent trace aborts, eliminate per-frame table garbage, and bridge C/SDL libraries via FFI.", ["Keep hot numerical loops flat and free of closures.", "Monitor LuaJIT GC step pause budgets.", "Expose contiguous C structs cleanly over FFI."])
            ],
            "javascript" =>
            [
                new("Beginner", "Clamped `requestAnimationFrame` & HiDPI Canvas", "Write deterministic browser game loops scaling properly on Retina displays.", ["Multiply backing canvas resolution by `devicePixelRatio`.", "Clamp `dt` cleanly to `0.05s` on tab resume.", "Track pressed keys cleanly inside a `Set`."]),
                new("Intermediate", "Typed Arrays, Offscreen Buffers & Audio Unlock", "Eliminate GC frame drops and initialize WebAudio reliably after user interaction.", ["Recycle entity pools rather than allocating objects.", "Batch grid/background layers on offscreen canvas.", "Resume `AudioContext` strictly on pointer/key gesture."]),
                new("Advanced", "WebGL2 Instancing, Workers & Frame Telemetry", "Scale rendering cleanly through GPU buffers and DevTools performance flamecharts.", ["Offload procedural terrain gen to Web Workers.", "Render tile layers with WebGL instanced quads.", "Inspect memory sawtooth curves in Chrome DevTools."])
            ],
            "python" =>
            [
                new("Beginner", "Pygame-CE Fixed Clock Loop & Normalized Vectors", "Move sprites smoothly with `pygame.Vector2`, `Rect` collision, and `clock.tick(60)`.", ["Clamp `dt` cleanly and normalize vectors safely.", "Separate update state cleanly from `blit()`.", "Group modular sprites with clean class helpers."]),
                new("Intermediate", "Asset Validators & Blender (`bpy`) Automation", "Write reproducible CLI scripts validating textures, JSON maps, and exporting rigged meshes.", ["Validate atlas power-of-two bounds in CI.", "Batch export FBX/glTF LODs from Blender `bpy`.", "Generate collision/tile manifests cleanly."]),
                new("Advanced", "Profiling Hot Python Loops & C Extensions", "Identify slow inner passes via `cProfile` and vectorize dense math buffers.", ["Profile prototype bottlenecks using `cProfile`.", "Batch blit sprites cleanly via `fblits()`.", "Inspect bytecode costs cleanly when needed."])
            ],
            "glsl" =>
            [
                new("Beginner", "UV Coordinates, Texture Sampling & Branchless Mixing", "Compute crisp color ramps, UV tiling, and flash damage tinting cleanly without branches.", ["Remap `UV` coordinates around center `(0.5, 0.5)`.", "Replace `if/else` thresholds with `step` / `mix`.", "Combine time sine pulses smoothly for glows."]),
                new("Intermediate", "2D SDF Geometry, Dissolves & Normal Lighting", "Use analytical signed distance functions, `fwidth()` anti-aliasing, and lighting dot products.", ["Build clean SDF shapes with smooth edges.", "Apply noise cutoff masks for dissolve trails.", "Evaluate directional diffuse + Fresnel rim."]),
                new("Advanced", "Post-Process Framebuffers & RenderDoc Profiling", "Build dual-pass blur, HDR bloom thresholds, and optimize register pressure on GPUs.", ["Split separable horizontal/vertical blurs.", "Inspect fragment ALU cycles inside RenderDoc.", "Avoid dependent texture fetches in inner loops."])
            ],
            "unity" =>
            [
                new("Beginner", "Prefabs, MonoBehaviour Lifecycle & 2D/3D Physics", "Cache components in `Awake()`, handle input in `Update()`, and drive physics in `FixedUpdate()`.", ["Enable `.meta` version tracking properly.", "Build your first Prefab + `Rigidbody2D` player.", "Verify Camera follows in `LateUpdate()` cleanly."]),
                new("Intermediate", "ScriptableObject Architectures & Input System", "Decouple stats/events via ScriptableObject assets and `.asmdef` compilation boundaries.", ["Create `.asmdef` files per feature folder.", "Use Unity `InputSystem` action maps cleanly.", "Wire `ObjectPool<T>` for frequent projectiles."]),
                new("Advanced", "URP Custom Passes, Profiler Markers & Burst/Jobs", "Eliminate GC.Alloc frame drops, tune SRP Batcher compatibility, and write custom passes.", ["Profile combat frames for `GC.Alloc` spikes.", "Ensure shader materials align with SRP Batcher.", "Offload crowd transforms with Jobs/Burst."])
            ],
            "godot" =>
            [
                new("Beginner", "Nodes, Scenes, Signals & `CharacterBody2D`", "Compose nested `.tscn` scenes, connect signals, and tune `move_and_slide()` smoothly.", ["Keep `CharacterBody2D` as clean collider root.", "Remember NOT to double-multiply `velocity` by `delta`.", "Set distinct `collision_layer` / `collision_mask`."]),
                new("Intermediate", "Custom `Resource` Data & `CanvasLayer` UI", "Drive weapons/enemies from `.tres` configs, build crisp HUD layers, and save to `user://`.", ["Separate world cameras from HUD `CanvasLayer`.", "Build reusable Hurtbox/Health child nodes.", "Configure project export presets early."]),
                new("Advanced", "GDShader Effects, Viewport Scaling & Server RIDs", "Write custom shaders, crisp pixel-art viewports, and optimize massive bullet counts.", ["Tune crisp `viewport` / integer stretch modes.", "Author `.gdshader` hit/dissolve passes.", "Profile physics & draw calls via Monitors."])
            ],
            "unreal" =>
            [
                new("Beginner", "Actors, Components, Enhanced Input & Blueprints", "Master `ACharacter`, `UCharacterMovementComponent`, and Blueprint extension of C++ classes.", ["Bind movement via `EnhancedInputComponent`.", "Expose safe parameters with `UPROPERTY` macros.", "Inspect `GameMode` + `PlayerController` splits."]),
                new("Intermediate", "Gameplay Framework, Interfaces & UMG Binding", "Structure clean UI event dispatch, DataAssets, and `Target.cs` / `Build.cs` module separation.", ["Use C++ base actors + Blueprint cosmetic children.", "Subscribe HUD widgets cleanly via multicast delegates.", "Enable incremental Live Coding / Hot Reload safely."]),
                new("Advanced", "Gameplay Ability System (GAS), Insights & Replication", "Build networked abilities, profile thread stalls in Unreal Insights, and manage async assets.", ["Trace frame spikes in Unreal Insights.", "Inspect `stat unit` and shader caches cleanly.", "Design server-validated combat capabilities."])
            ],
            "monogame" =>
            [
                new("Beginner", "Game1 Loop, ContentManager & Crisp SpriteBatch", "Initialize `DesktopGL`, load textures cleanly, and draw pixel art with `PointClamp`.", ["Run fixed or clamped variable timestep updates.", "Configure `SamplerState.PointClamp` for pixels.", "Create clean `Camera2D` matrix transforms."]),
                new("Intermediate", "Custom Scenes, RenderTarget2D & Input Wrappers", "Add integer pixel-perfect upscaling targets, input snapshots, and typed state managers.", ["Render world at virtual 320x180 `RenderTarget2D`.", "Build clean `Previous` vs `Current` keyboard helpers.", "Pre-warm projectile pools cleanly."]),
                new("Advanced", "Custom HLSL Effect Shaders & Arch ECS Scaling", "Write custom sprite shaders, batch geometry buffers, and scale 10k entities with Arch ECS.", ["Sort draws by texture/layer cleanly.", "Profile GC pressure via `dotnet-counters`.", "Author custom post-process `Effect` passes."])
            ],
            _ => GetAreaEnrichment(fallbackAreaKey).LearningPath
        };

    public MechanicAdvisoryDto GetMechanicAdvisory(string mechanicSlug) => mechanicSlug.ToLowerInvariant() switch
    {
        "2d-platformer-movement" => new(
            mechanicSlug,
            ["Tight precision platformers, Metroidvanias, and action-adventure side-scrollers requiring responsive turning and air control."],
            ["Physics-heavy puzzle games where real box friction, rolling momentum, and tumbling rigidbodies define core puzzles."],
            ["Cache ground-check collider results once per fixed tick; keep acceleration/deceleration smooth via `MoveTowards` rather than trig calls."]),
        "2d-top-down-movement" => new(
            mechanicSlug,
            ["Top-down shooters, Zelda-like action RPGs, roguelikes, and twin-stick dungeon crawlers."],
            ["Grid-locked tactical turn-based games where actors snap discretely from tile center to tile center."],
            ["Guard `if (input.LengthSquared() > 1f)` cleanly to clamp keyboard diagonal boosts and analog stick full-range smoothly."]),
        "3d-first-person-movement" => new(
            mechanicSlug,
            ["First-person shooters, immersive sims, horror exploration games, and parkour movement sandboxes."],
            ["Multiplayer melee brawlers or precision platformers where peripheral ledge visibility below your feet is critical."],
            ["Drive horizontal velocity on kinematic capsules (`CharacterController` / `CharacterBody3D`), clamp pitch cleanly to `[-85°, +85°]`, and avoid rotating root physics shapes during mouse look."]),
        "3d-third-person-movement" => new(
            mechanicSlug,
            ["3D action-adventures, Souls-like combat, and open-world traversal where spatial character orientation matters."],
            ["Compact interior corridor games where third-person camera collision booms jump wildly against narrow walls."],
            ["Project flattened camera `Forward`/`Right` vectors onto the horizontal ground plane once per tick, and smooth facing yaw with `SmoothDampAngle` / Quaternion Slerp."]),
        "jumping-and-double-jumping" => new(
            mechanicSlug,
            ["Every action platformer benefiting from forgiving Coyote Time (`~0.1s`), Jump Buffering (`~0.12s`), and snappy gravity asymmetry."],
            ["Slow climbing/realistic survival sims where weighty commitment and predictable ballistic trajectories are intentional."],
            ["Reset jump buffer & air-jump counters explicitly on the exact landing transition (`wasGrounded == false && isGrounded == true`)."]),
        "dash-and-sprint" => new(
            mechanicSlug,
            ["High-mobility action games needing crisp iFrames, burst repositioning, gap clears, or stamina management."],
            ["Slow horror pacing where sudden burst dashes trivialize tension and enemy threat spacing."],
            ["Temporarily override vertical gravity during horizontal dashes, and trigger a pooled dash-afterimage instead of allocating sprites every 20ms."]),
        "finite-state-machine" => new(
            mechanicSlug,
            ["Controlling mutually exclusive player locomotion/combat modes or clear AI Patrol/Chase/Attack transitions."],
            ["Large combinatoric behaviors (e.g., Aiming + Reloading + Walking simultaneously) where two orthogonal FSMs or layered state masks are cleaner than exploding 25 combined states."],
            ["Reuse pre-allocated state instances per actor rather than allocating `new JumpState()` on every single transition."]),
        "health-and-damage" => new(
            mechanicSlug,
            ["Virtually any combat or hazard game requiring deterministic iFrames, knockback vectors, hitstop, and clean HUD event notification."],
            ["One-hit puzzle-fail states (`Celeste` spikes) where instant reset skips partial HP bars entirely."],
            ["Emit lightweight value events (`readonly record struct`) when HP alters so HUD widgets stay completely asleep during non-combat frames."]),
        "projectile-system" => new(
            mechanicSlug,
            ["Shooters, bullet-hell encounters, wizard combat, and fast-moving thrown abilities."],
            ["Instant-hit laser/sniper rifles where immediate swept raycast hitscan eliminates projectile travel frames entirely."],
            ["Mandatory Object Pooling + swept segment/raycast collision checks between `[prevPos, nextPos]` to guarantee zero GC spikes and zero wall tunneling."]),
        _ => new(
            mechanicSlug,
            ["Enemy encounters requiring clear aggro ranges, line-of-sight checks, and smooth transitions back to patrol routes."],
            ["Crowd simulations of 2,000+ units where per-agent A* & full physics raycasts must yield to flow fields."],
            ["Run AI line-of-sight / target scans on staggered fixed intervals (`0.1s–0.2s` offset by enemy ID) instead of testing 50 enemies in frame 0."])
    };

    public TemplateGuideDto GetTemplateGuide(string templateSlug) => templateSlug.ToLowerInvariant() switch
    {
        "godot-2d-platformer" => new(
            templateSlug,
            ["Valid `project.godot` configured for Godot 4.3+ Forward+/Compatibility.", "Pre-wired `scenes/main.tscn` floor world and `scenes/player.tscn` CharacterBody2D.", "Full `scripts/player_controller.gd` implementing coyote time & jump buffer.", "CC0 vector `assets/icon.svg`, README, and MIT LICENSE."],
            ["Download and extract the ZIP into an empty workspace folder.", "Open Godot 4.3+ Project Manager -> click Import -> choose `project.godot`.", "Press F5 (Play Project) and move with A/D + Space."],
            ["Always import via `project.godot` rather than opening `.gd` files individually.", "Check Project Settings -> Input Map if mapping custom controller buttons."]),
        "unity-2d-platformer" => new(
            templateSlug,
            ["Valid `Packages/manifest.json` & `ProjectSettings/ProjectVersion.txt`.", "Clean assembly definition (`Assets/Scripts/*.asmdef`) preventing global compile waits.", "`PlayerController2D.cs` with deterministic `.meta` GUID sidecars.", "README and MIT LICENSE."],
            ["Extract the ZIP cleanly on disk.", "Open Unity Hub -> Add -> Add project from disk -> pick extracted folder.", "Create or open a 2D scene, add `PlayerController2D` + `Rigidbody2D` + `Collider2D` to a Player GameObject, and press Play."],
            ["Never delete `.meta` files—Unity tracks script GUIDs through them.", "Check Edit -> Project Settings -> Physics 2D gravity matches your scale."]),
        "godot-top-down" => new(
            templateSlug,
            ["Clean `project.godot` preset for 2D top-down camera & zero gravity.", "`scenes/main.tscn` & `scenes/player.tscn` ready to run immediately.", "`scripts/top_down_controller.gd` using normalized `Input.get_vector()` acceleration.", "README, MIT LICENSE, and SVG icon."],
            ["Extract the archive and import `project.godot` into Godot 4.3+.", "Press F5 immediately to run `scenes/main.tscn`.", "Move smoothly in 8 directions via WASD / Arrow keys."],
            ["Keep `motion_mode = FLOATING` on `CharacterBody2D` for top-down motion so wall sliding doesn't apply floor-snapping."]),
        "unity-top-down" => new(
            templateSlug,
            ["Complete `Packages/manifest.json` & `ProjectVersion.txt`.", "`TopDownController2D.cs` configured for zero-gravity top-down physics.", "Isolated `.asmdef` assembly manifest + deterministic `.meta` files."],
            ["Extract ZIP and open folder from Unity Hub.", "Attach `TopDownController2D.cs` + zero-gravity `Rigidbody2D` to your player sprite.", "Run Play Mode and move via WASD / Arrow keys."],
            ["Set `Rigidbody2D.gravityScale = 0` and freeze Z rotation so top-down bumpers never tip your player sprite."]),
        "unity-third-person" => new(
            templateSlug,
            ["Unity URP-ready starter package & ProjectVersion setup.", "`ThirdPersonMover.cs` with camera-relative XZ vectors & `SmoothDampAngle` rotation.", "Modular `.asmdef` & clean `.meta` GUIDs."],
            ["Extract ZIP and add folder inside Unity Hub.", "Create a scene with Ground collider, Main Camera, and Player `CharacterController` + `ThirdPersonMover`.", "Assign Main Camera reference if tagged properly and hit Play."],
            ["Always apply explicit downward gravity in `CharacterController` (`_velocity.y`) because `CharacterController` ignores Rigidbody forces."]),
        "unreal-third-person" => new(
            templateSlug,
            ["Valid UE 5.4 `.uproject` module descriptor.", "`Target.cs`, `Editor.Target.cs`, and `.Build.cs` C++ module definitions.", "`AGrailCharacter.h` & `.cpp` following strict `.generated.h` include rules.", "Clean README and MIT LICENSE."],
            ["Requires Visual Studio 2022 (Windows), Xcode (macOS), or Rider + Unreal Engine 5.4.", "Right-click the `.uproject` file -> Generate Visual Studio project files.", "Compile Development Editor cleanly, then open `.uproject` in Unreal Editor 5.4."],
            ["Never add an `#include` BELOW `#include \"GrailCharacter.generated.h\"`—UHT requires `.generated.h` to be the final header include."]),
        "csharp-finite-state-machine" => new(
            templateSlug,
            ["Standalone `.csproj` targeting `.NET 10` LTS.", "Runnable `Program.cs` console simulation trace.", "Clean `IState.cs`, `StateMachine.cs`, and `PlayerStates.cs` modules.", "CI build-verified zero-warning codebase."],
            ["Extract the ZIP cleanly.", "Open terminal inside the extracted folder.", "Run `dotnet run` to watch live Idle -> Run -> Jump transitions execute deterministically."],
            ["Requires `.NET 10 SDK` installed locally (`dotnet --version`)."]),
        _ => new(
            templateSlug,
            ["Ready-to-compile `.NET 10` DesktopGL `.csproj` & `Program.cs`.", "Complete `Game1.cs` loop with keyboard 8-way normalized movement & 1x1 procedural `Texture2D`.", "Starter `Content/Content.mgcb` pipeline asset file.", "CI build-verified runnable starter."],
            ["Extract the ZIP archive.", "Run `dotnet restore` and `dotnet run` from terminal inside the extracted folder.", "Move with WASD or Arrow keys; press Escape to close cleanly."],
            ["If editing `Content.mgcb`, ensure `dotnet mgcb-editor` tool is restored or keep procedural textures initially."])
    };
}
