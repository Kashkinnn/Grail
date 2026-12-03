using Grail.Core.Interfaces;

namespace Grail.Application.Services;

public sealed class DashboardService
{
    private readonly ICodexRepository _codex;
    private readonly IMechanicRepository _mechanics;
    private readonly IBlueprintRepository _blueprints;
    private readonly IDemonstrationRepository _demos;
    private readonly IProjectTemplateRepository _templates;
    private readonly ISnippetRepository _snippets;
    private readonly IPersonalizationRepository _personalization;

    public DashboardService(
        ICodexRepository codex,
        IMechanicRepository mechanics,
        IBlueprintRepository blueprints,
        IDemonstrationRepository demos,
        IProjectTemplateRepository templates,
        ISnippetRepository snippets,
        IPersonalizationRepository personalization)
    {
        _codex = codex;
        _mechanics = mechanics;
        _blueprints = blueprints;
        _demos = demos;
        _templates = templates;
        _snippets = snippets;
        _personalization = personalization;
    }

    public async Task<Models.DashboardSummaryDto> GetSummaryAsync(CancellationToken ct = default)
    {
        var articles = await _codex.GetAllAsync(ct);
        var mechanics = await _mechanics.GetAllAsync(ct: ct);
        var blueprints = await _blueprints.GetAllAsync(ct: ct);
        var demos = await _demos.GetAllAsync(ct);
        var templates = await _templates.GetAllAsync(ct: ct);
        var snippets = await _snippets.GetAllAsync(ct: ct);
        var bookmarks = await _personalization.GetBookmarksAsync(ct);

        return new Models.DashboardSummaryDto(
            LanguageCount: articles.Count(a => a.Category == Core.Enums.CodexCategory.Language),
            EngineCount: articles.Count(a => a.Category == Core.Enums.CodexCategory.Engine),
            MechanicCount: mechanics.Count,
            BlueprintCount: blueprints.Count,
            DemoCount: demos.Count,
            TemplateCount: templates.Count,
            SnippetCount: snippets.Count,
            BookmarkCount: bookmarks.Count);
    }
}
