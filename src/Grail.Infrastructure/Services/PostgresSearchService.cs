using System.Data;
using System.Data.Common;
using Grail.Application.Models;
using Grail.Application.Services;
using Grail.Core.Enums;
using Grail.Core.Interfaces;
using Grail.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Grail.Infrastructure.Services;

/// <summary>
/// Full-text search and indexing service backed by PostgreSQL tsvector/GIN and ILIKE alias matching.
/// </summary>
public sealed class PostgresSearchService(GrailDbContext db, IResourceCatalogService? resourceCatalog = null)
    : ISearchService, ISearchIndexer
{
    public async Task RebuildIndexAsync(CancellationToken ct = default)
    {
        var conn = db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(ct);

        await using var tx = await conn.BeginTransactionAsync(ct);

        await ExecAsync(conn, tx, """TRUNCATE TABLE public."SearchDocuments" RESTART IDENTITY;""", ct);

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

            await InsertDocAsync(conn, tx,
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

            await InsertDocAsync(conn, tx,
                EntityKind.Mechanic, m.Slug, $"/build/mechanics/{m.Slug}", m.Description, m.Category,
                engines, langs, m.Difficulty.ToString(),
                m.Title, FtsQuerySanitizer.NormalizeAliases(m.TagsCsv), body, ct);
        }

        var blueprints = await db.SceneBlueprints.AsNoTracking().ToListAsync(ct);
        foreach (var bp in blueprints)
        {
            await InsertDocAsync(conn, tx,
                EntityKind.SceneBlueprint, bp.Slug, $"/build/blueprints/{bp.Slug}", bp.Description, bp.Archetype,
                bp.Engine.ToString(), "", "Intermediate",
                bp.Title, bp.Engine.ToString(), bp.Description, ct);
        }

        var demos = await db.Demonstrations.AsNoTracking().ToListAsync(ct);
        foreach (var d in demos)
        {
            await InsertDocAsync(conn, tx,
                EntityKind.Demonstration, d.Slug, $"/build/demos/{d.Slug}", d.Summary, d.Category,
                "EngineAgnostic", "JavaScript", d.Difficulty.ToString(),
                d.Title, d.Category, $"{d.Summary} {d.EngineCaveat}", ct);
        }

        var templates = await db.ProjectTemplates.AsNoTracking().ToListAsync(ct);
        foreach (var t in templates)
        {
            await InsertDocAsync(conn, tx,
                EntityKind.ProjectTemplate, t.Slug, $"/resources/forge#{t.Slug}", t.Description, "Project Forge",
                t.Engine.ToString(), t.Language.ToString(), t.Difficulty.ToString(),
                t.Title, FtsQuerySanitizer.NormalizeAliases($"{t.Engine} {t.Language}"), t.Description, ct);
        }

        var snippets = await db.CodeSnippets.AsNoTracking().ToListAsync(ct);
        foreach (var s in snippets)
        {
            await InsertDocAsync(conn, tx,
                EntityKind.CodeSnippet, s.Slug, $"/resources/snippets#{s.Slug}", s.Description, s.Category,
                s.Engine.ToString(), s.Language.ToString(), "Intermediate",
                s.Title, FtsQuerySanitizer.NormalizeAliases($"{s.TagsCsv} {s.Language} {s.Engine}"), s.Description, ct);
        }

        await InsertDocAsync(conn, tx,
            EntityKind.Demonstration, "user-code-sandbox", "/build/sandbox",
            "Write and test live Top-Down, Platformer, and 3D gameplay code in C#, GDScript, C++, Lua, JavaScript, or Python.",
            "Sandbox", "EngineAgnostic", "Multi", "Beginner",
            "User Code Sandbox (Top-Down, Platformer & 3D)",
            "sandbox playground editor topdown platformer 3d c# gdscript c++ lua javascript python live csharp cpp",
            "Interactive 60Hz user code sandbox supporting Top-Down, Platformer, and 3D movement controllers in C#, GDScript, C++, Lua, JavaScript, and Python.", ct);

        if (resourceCatalog is not null)
        {
            foreach (var r in resourceCatalog.GetAllResources())
            {
                await InsertDocAsync(conn, tx,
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
        var normalizedPlain = FtsQuerySanitizer.NormalizeAliases(query.Query?.Trim() ?? "");
        if (normalizedPlain.Length > 200)
            normalizedPlain = normalizedPlain[..200];

        var hasText = !string.IsNullOrEmpty(sanitized);
        var searchTokens = sanitized
            .Replace("\"", "")
            .Replace("*", "")
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var ftsPlainText = string.Join(" ", searchTokens);
        var hasFtsTokens = !string.IsNullOrWhiteSpace(ftsPlainText);

        var conn = db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(ct);

        await using var cmd = conn.CreateCommand();
        var whereClauses = new List<string>();

        if (hasText && hasFtsTokens)
        {
            whereClauses.Add("""
                (
                    to_tsvector('english', coalesce("Title", '') || ' ' || coalesce("Keywords", '') || ' ' || coalesce("BodyText", ''))
                    @@ websearch_to_tsquery('english', @ftsQ)
                    OR "Title" ILIKE @likeQ
                    OR "Keywords" ILIKE @likeQ
                    OR "Subtitle" ILIKE @likeQ
                )
                """);
            AddParam(cmd, "@ftsQ", ftsPlainText);
            AddParam(cmd, "@likeQ", $"%{EscapeLike(ftsPlainText.Split(' ')[0])}%");
        }
        else if (hasText)
        {
            whereClauses.Add("""("Title" ILIKE @likeQ OR "Keywords" ILIKE @likeQ OR "Subtitle" ILIKE @likeQ)""");
            AddParam(cmd, "@likeQ", $"%{EscapeLike(normalizedPlain)}%");
        }

        if (query.EntityKind.HasValue)
        {
            whereClauses.Add(""" "EntityKind" = @kind """);
            AddParam(cmd, "@kind", query.EntityKind.Value.ToString());
        }
        if (query.Engine.HasValue)
        {
            whereClauses.Add(""" "Engine" ILIKE @engine """);
            AddParam(cmd, "@engine", $"%{EscapeLike(query.Engine.Value.ToString())}%");
        }
        if (query.Language.HasValue)
        {
            whereClauses.Add(""" "Language" ILIKE @lang """);
            AddParam(cmd, "@lang", $"%{EscapeLike(query.Language.Value.ToString())}%");
        }
        if (query.Difficulty.HasValue)
        {
            whereClauses.Add(""" "Difficulty" = @diff """);
            AddParam(cmd, "@diff", query.Difficulty.Value.ToString());
        }
        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            whereClauses.Add(""" "Category" = @cat """);
            AddParam(cmd, "@cat", query.Category.Trim());
        }

        if (whereClauses.Count == 0)
            return [];

        var whereSql = string.Join(" AND ", whereClauses);
        var rankExpr = hasText && hasFtsTokens
            ? """
              ts_rank(
                  setweight(to_tsvector('english', coalesce("Title", '')), 'A') ||
                  setweight(to_tsvector('english', coalesce("Keywords", '')), 'B') ||
                  setweight(to_tsvector('english', coalesce("BodyText", '')), 'C'),
                  websearch_to_tsquery('english', @ftsQ)
              )
              """
            : "0.0";

        cmd.CommandText = $"""
            SELECT "EntityKind", "Slug", "Url", "Subtitle", "Category", "Engine", "Language", "Difficulty", "Title",
                   {rankExpr} AS "RankScore"
            FROM public."SearchDocuments"
            WHERE {whereSql}
            ORDER BY "RankScore" DESC, "Title" ASC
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
                var subtitle = reader.GetString(3);

                results.Add(new SearchResultItem(
                    EntityKind: kind,
                    Slug: reader.GetString(1),
                    Title: displayTitle,
                    Subtitle: subtitle,
                    Category: reader.GetString(4),
                    Url: reader.GetString(2),
                    SnippetHtml: subtitle,
                    Rank: reader.GetDouble(9),
                    EngineBadge: NullIfEmpty(reader.GetString(5)),
                    LanguageBadge: NullIfEmpty(reader.GetString(6)),
                    DifficultyBadge: NullIfEmpty(reader.GetString(7))));
            }
        }
        catch (PostgresException)
        {
            return [];
        }

        return results;
    }

    private static string EscapeLike(string value)
        => value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private static string? NullIfEmpty(string s) => string.IsNullOrWhiteSpace(s) ? null : s;

    private static async Task ExecAsync(DbConnection conn, DbTransaction tx, string sql, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task InsertDocAsync(
        DbConnection conn,
        DbTransaction tx,
        EntityKind kind, string slug, string url, string subtitle, string category,
        string engine, string language, string difficulty,
        string title, string keywords, string body, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO public."SearchDocuments"
                ("EntityKind", "Slug", "Url", "Subtitle", "Category", "Engine", "Language", "Difficulty", "Title", "Keywords", "BodyText")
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

    private static void AddParam(DbCommand cmd, string name, object value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.Value = value;
        cmd.Parameters.Add(p);
    }
}
