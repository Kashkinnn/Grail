using Grail.Core.Entities;
using Grail.Core.Enums;

namespace Grail.Core.Interfaces;

public interface ICodexRepository
{
    Task<IReadOnlyList<CodexArticle>> GetByCategoryAsync(CodexCategory category, CancellationToken ct = default);
    Task<CodexArticle?> GetBySlugAsync(CodexCategory category, string slug, CancellationToken ct = default);
    Task<CodexArticle?> GetAnyBySlugAsync(string slug, CancellationToken ct = default);
    Task<IReadOnlyList<CodexArticle>> GetAllAsync(CancellationToken ct = default);
}

public interface IMechanicRepository
{
    Task<IReadOnlyList<Mechanic>> GetAllAsync(string? category = null, EngineKind? engine = null, LanguageKind? language = null, DifficultyLevel? difficulty = null, CancellationToken ct = default);
    Task<Mechanic?> GetBySlugAsync(string slug, CancellationToken ct = default);
}

public interface IBlueprintRepository
{
    Task<IReadOnlyList<SceneBlueprint>> GetAllAsync(EngineKind? engine = null, CancellationToken ct = default);
    Task<SceneBlueprint?> GetBySlugAsync(string slug, CancellationToken ct = default);
}

public interface IDemonstrationRepository
{
    Task<IReadOnlyList<Demonstration>> GetAllAsync(CancellationToken ct = default);
    Task<Demonstration?> GetBySlugAsync(string slug, CancellationToken ct = default);
}

public interface IProjectTemplateRepository
{
    Task<IReadOnlyList<ProjectTemplate>> GetAllAsync(EngineKind? engine = null, CancellationToken ct = default);
    Task<ProjectTemplate?> GetBySlugAsync(string slug, CancellationToken ct = default);
}

public interface ISnippetRepository
{
    Task<IReadOnlyList<CodeSnippet>> GetAllAsync(EngineKind? engine = null, LanguageKind? language = null, CancellationToken ct = default);
    Task<CodeSnippet?> GetBySlugAsync(string slug, CancellationToken ct = default);
}

public interface IPersonalizationRepository
{
    Task<IReadOnlyList<Bookmark>> GetBookmarksAsync(CancellationToken ct = default);
    Task<bool> IsBookmarkedAsync(EntityKind kind, string slug, CancellationToken ct = default);
    Task<bool> ToggleBookmarkAsync(Bookmark bookmark, CancellationToken ct = default);
    Task RemoveBookmarkAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<RecentlyViewedItem>> GetRecentlyViewedAsync(int limit = 20, CancellationToken ct = default);
    Task RecordViewAsync(EntityKind kind, string slug, string title, string url, CancellationToken ct = default);
    Task ClearRecentlyViewedAsync(CancellationToken ct = default);
}

public sealed record SearchQuery(
    string Query,
    EntityKind? EntityKind = null,
    EngineKind? Engine = null,
    LanguageKind? Language = null,
    DifficultyLevel? Difficulty = null,
    string? Category = null,
    int Limit = 30);

public sealed record SearchResultItem(
    EntityKind EntityKind,
    string Slug,
    string Title,
    string Subtitle,
    string Category,
    string Url,
    string SnippetHtml,
    double Rank,
    string? EngineBadge = null,
    string? LanguageBadge = null,
    string? DifficultyBadge = null);

public interface ISearchService
{
    Task<IReadOnlyList<SearchResultItem>> SearchAsync(SearchQuery query, CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetSuggestionsAsync(string prefix, CancellationToken ct = default);
}

public sealed record ForgeArchiveResult(
    bool Success,
    string FileName,
    byte[] Content,
    string Sha256,
    string? ErrorMessage = null);

public interface IForgeService
{
    Task<ForgeArchiveResult> BuildArchiveAsync(string templateSlug, string projectName, CancellationToken ct = default);
    bool ValidateProjectName(string projectName, out string? error);
}

public interface IMarkdownService
{
    string RenderSafeHtml(string markdown);
}
