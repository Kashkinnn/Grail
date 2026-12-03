using System.Data;
using Grail.Application.Models;
using Grail.Application.Services;
using Grail.Core.Enums;
using Grail.Core.Interfaces;
using Grail.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Grail.Infrastructure.Services;

public sealed class SqliteFtsSearchService(GrailDbContext db, IResourceCatalogService? resourceCatalog = null) : ISearchService
{
    public async Task RebuildIndexAsync(CancellationToken ct = default)
    {
        var conn = db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(ct);

        await using var tx = await conn.BeginTransactionAsync(ct);

        await ExecAsync(conn, tx, """
            DROP TABLE IF EXISTS GlobalSearchFts;
            CREATE VIRTUAL TABLE GlobalSearchFts USING fts5(
                EntityKind UNINDEXED,
                Slug UNINDEXED,
                Url UNINDEXED,
                Subtitle UNINDEXED,
                Category UNINDEXED,
                Engine UNINDEXED,
                Language UNINDEXED,
                Difficulty UNINDEXED,
                Title,
                Keywords,
                BodyText,
                tokenize = 'unicode61 tokenchars ''+#_-'''
            );
            """, ct);

        var articles = await db.CodexArticles.AsNoTracking().ToListAsync(ct);
        foreach (var a in articles)
        {
            var url = a.Category switch
            {
                CodexCategory.Language => $"/learn/languages/{a.Slug}",
                CodexCategory.Engine => $"/learn/engines/{a.Slug}",
                CodexCategory.Graphics => $"/learn/graphics/{a.Slug}",
                CodexCategory.Mathematics => $"/learn/math/{a.Slug}",
                CodexCategory.Architecture => $"/learn/architecture/{a.Slug}",
                CodexCategory.DesignPattern => $"/resources/patterns/{a.Slug}",
                CodexCategory.Debugging => $"/resources/debugging/{a.Slug}",
                _ => $"/learn/languages/{a.Slug}"
            };

            var keywords = FtsQuerySanitizer.NormalizeAliases($"{a.SubCategory} {a.TagsCsv} {a.EngineVersion}");
            var body = FtsQuerySanitizer.NormalizeAliases($"{a.Summary} {a.OverviewMarkdown} {a.SyntaxMarkdown} {a.PatternsMarkdown}");

            await InsertFtsRowAsync(conn, tx,
                EntityKind.CodexArticle, a.Slug, url, a.Summary, a.Category.ToString(),
                a.Category == CodexCategory.Engine ? a.SubCategory : "",
                a.Category == CodexCategory.Language ? a.SubCategory : "",
                a.Difficulty.ToString(),
                FtsQuerySanitizer.NormalizeAliases(a.Title) + " | " + a.Title,
                keywords, body, ct);
        }

        var mechanics = await db.Mechanics.AsNoTracking().Include(m => m.Implementations).ToListAsync(ct);
        foreach (var m in mechanics)
        {
            var engines = string.Join(",", m.Implementations.Select(i => i.Engine.ToString()));
            var langs = string.Join(",", m.Implementations.Select(i => i.Language.ToString()));
            var body = FtsQuerySanitizer.NormalizeAliases($"{m.Description} {m.ExpectedResult} {m.ImplementationExplanation}");

            await InsertFtsRowAsync(conn, tx,
                EntityKind.Mechanic, m.Slug, $"/build/mechanics/{m.Slug}", m.Description, m.Category,
                engines, langs, m.Difficulty.ToString(),
                m.Title, FtsQuerySanitizer.NormalizeAliases(m.TagsCsv), body, ct);
        }

        var blueprints = await db.SceneBlueprints.AsNoTracking().ToListAsync(ct);
        foreach (var bp in blueprints)
        {
            await InsertFtsRowAsync(conn, tx,
                EntityKind.SceneBlueprint, bp.Slug, $"/build/blueprints/{bp.Slug}", bp.Description, bp.Archetype,
                bp.Engine.ToString(), "", "Intermediate",
                bp.Title, bp.Engine.ToString(), bp.Description, ct);
        }

        var demos = await db.Demonstrations.AsNoTracking().ToListAsync(ct);
        foreach (var d in demos)
        {
            await InsertFtsRowAsync(conn, tx,
                EntityKind.Demonstration, d.Slug, $"/build/demos/{d.Slug}", d.Summary, d.Category,
                "EngineAgnostic", "JavaScript", d.Difficulty.ToString(),
                d.Title, d.Category, $"{d.Summary} {d.EngineCaveat}", ct);
        }

        var templates = await db.ProjectTemplates.AsNoTracking().ToListAsync(ct);
        foreach (var t in templates)
        {
            await InsertFtsRowAsync(conn, tx,
                EntityKind.ProjectTemplate, t.Slug, $"/resources/forge#{t.Slug}", t.Description, "Project Forge",
                t.Engine.ToString(), t.Language.ToString(), t.Difficulty.ToString(),
                t.Title, FtsQuerySanitizer.NormalizeAliases($"{t.Engine} {t.Language}"), t.Description, ct);
        }

        var snippets = await db.CodeSnippets.AsNoTracking().ToListAsync(ct);
        foreach (var s in snippets)
        {
            await InsertFtsRowAsync(conn, tx,
                EntityKind.CodeSnippet, s.Slug, $"/resources/snippets#{s.Slug}", s.Description, s.Category,
                s.Engine.ToString(), s.Language.ToString(), "Intermediate",
                s.Title, FtsQuerySanitizer.NormalizeAliases($"{s.TagsCsv} {s.Language} {s.Engine}"), s.Description, ct);
        }

        await InsertFtsRowAsync(conn, tx,
            EntityKind.Demonstration, "user-code-sandbox", "/build/sandbox",
            "Write and test live Top-Down, Platformer, and 3D gameplay code in C#, GDScript, C++, Lua, JavaScript, or Python.",
            "Sandbox", "EngineAgnostic", "Multi", "Beginner",
            "User Code Sandbox (Top-Down, Platformer & 3D)",
            "sandbox playground editor topdown platformer 3d c# gdscript c++ lua javascript python live",
            "Interactive 60Hz user code sandbox supporting Top-Down, Platformer, and 3D movement controllers in C#, GDScript, C++, Lua, JavaScript, and Python.", ct);

        if (resourceCatalog is not null)
        {
            foreach (var r in resourceCatalog.GetAllResources())
            {
                await InsertFtsRowAsync(conn, tx,
                    EntityKind.Resource, r.Slug, r.Url, r.Description,
                    $"{r.AreaKey} · {r.Type}", "EngineAgnostic", "Multi", r.Level,
                    r.Title,
                    FtsQuerySanitizer.NormalizeAliases($"{r.AreaKey} {r.ItemSlug} {r.Type} {r.Source} {r.Level} {(r.IsFree ? "free" : "paid")}"),
                    $"{r.Source} — {r.Description}", ct);
            }
        }

        await tx.CommitAsync(ct);
    }

    public async Task<IReadOnlyList<SearchResultItem>> SearchAsync(SearchQuery query, CancellationToken ct = default)
    {
        var sanitized = FtsQuerySanitizer.SanitizeForMatch(query.Query);
        var hasText = !string.IsNullOrEmpty(sanitized);

        var conn = db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(ct);

        await using var cmd = conn.CreateCommand();
        var whereClauses = new List<string>();

        if (hasText)
        {
            whereClauses.Add("GlobalSearchFts MATCH @q");
            AddParam(cmd, "@q", sanitized);
        }
        if (query.EntityKind.HasValue)
        {
            whereClauses.Add("EntityKind = @kind");
            AddParam(cmd, "@kind", query.EntityKind.Value.ToString());
        }
        if (query.Engine.HasValue)
        {
            whereClauses.Add("Engine LIKE @engine");
            AddParam(cmd, "@engine", $"%{query.Engine.Value}%");
        }
        if (query.Language.HasValue)
        {
            whereClauses.Add("Language LIKE @lang");
            AddParam(cmd, "@lang", $"%{query.Language.Value}%");
        }
        if (query.Difficulty.HasValue)
        {
            whereClauses.Add("Difficulty = @diff");
            AddParam(cmd, "@diff", query.Difficulty.Value.ToString());
        }
        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            whereClauses.Add("Category = @cat");
            AddParam(cmd, "@cat", query.Category.Trim());
        }

        if (whereClauses.Count == 0)
            return [];

        var whereSql = string.Join(" AND ", whereClauses);
        var rankExpr = hasText ? "bm25(GlobalSearchFts, 10.0, 5.0, 1.0)" : "0.0";
        var snippetExpr = hasText ? "snippet(GlobalSearchFts, 10, '<mark>', '</mark>', '…', 18)" : "Subtitle";

        cmd.CommandText = $"""
            SELECT EntityKind, Slug, Url, Subtitle, Category, Engine, Language, Difficulty, Title,
                   {snippetExpr} AS SnippetHtml,
                   {rankExpr} AS RankScore
            FROM GlobalSearchFts
            WHERE {whereSql}
            ORDER BY RankScore ASC, Title ASC
            LIMIT @limit;
            """;
        AddParam(cmd, "@limit", Math.Clamp(query.Limit, 1, 50));

        var results = new List<SearchResultItem>();
        try
        {
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                var kindStr = reader.GetString(0);
                var kind = Enum.TryParse<EntityKind>(kindStr, out var parsedKind) ? parsedKind : EntityKind.CodexArticle;
                var rawTitle = reader.GetString(8);
                var displayTitle = rawTitle.Contains(" | ") ? rawTitle.Split(" | ").Last() : rawTitle;

                results.Add(new SearchResultItem(
                    EntityKind: kind,
                    Slug: reader.GetString(1),
                    Title: displayTitle,
                    Subtitle: reader.GetString(3),
                    Category: reader.GetString(4),
                    Url: reader.GetString(2),
                    SnippetHtml: reader.GetString(9),
                    Rank: reader.GetDouble(10),
                    EngineBadge: NullIfEmpty(reader.GetString(5)),
                    LanguageBadge: NullIfEmpty(reader.GetString(6)),
                    DifficultyBadge: NullIfEmpty(reader.GetString(7))));
            }
        }
        catch (SqliteException)
        {
            // Defensive fallback: never crash on unexpected FTS5 edge-case syntax
            return [];
        }

        return results;
    }

    public async Task<IReadOnlyList<string>> GetSuggestionsAsync(string prefix, CancellationToken ct = default)
    {
        var sanitized = FtsQuerySanitizer.SanitizeForMatch(prefix);
        if (string.IsNullOrEmpty(sanitized))
            return [];

        var results = await SearchAsync(new SearchQuery(prefix, Limit: 6), ct);
        return results.Select(r => r.Title).Distinct().ToList();
    }

    private static string? NullIfEmpty(string s) => string.IsNullOrWhiteSpace(s) ? null : s;

    private static async Task ExecAsync(System.Data.Common.DbConnection conn, System.Data.Common.DbTransaction tx, string sql, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task InsertFtsRowAsync(
        System.Data.Common.DbConnection conn,
        System.Data.Common.DbTransaction tx,
        EntityKind kind, string slug, string url, string subtitle, string category,
        string engine, string language, string difficulty,
        string title, string keywords, string body, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO GlobalSearchFts (EntityKind, Slug, Url, Subtitle, Category, Engine, Language, Difficulty, Title, Keywords, BodyText)
            VALUES (@kind, @slug, @url, @sub, @cat, @eng, @lang, @diff, @title, @kw, @body);
            """;
        AddParam(cmd, "@kind", kind.ToString());
        AddParam(cmd, "@slug", slug);
        AddParam(cmd, "@url", url);
        AddParam(cmd, "@sub", subtitle);
        AddParam(cmd, "@cat", category);
        AddParam(cmd, "@eng", engine);
        AddParam(cmd, "@lang", language);
        AddParam(cmd, "@diff", difficulty);
        AddParam(cmd, "@title", title);
        AddParam(cmd, "@kw", keywords);
        AddParam(cmd, "@body", body);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static void AddParam(System.Data.Common.DbCommand cmd, string name, object value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.Value = value;
        cmd.Parameters.Add(p);
    }
}
