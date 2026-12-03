namespace Grail.Application.Models;

public sealed record CodeExampleDto(
    string Title,
    string Language,
    string Engine,
    string EngineVersion,
    string FileName,
    string SetupNotes,
    string Code);

public sealed record ReferenceLinkDto(
    string Title,
    string Url,
    string Source);

public sealed record BlueprintNodeDto(
    string Id,
    string Name,
    string NodeType,
    string Description,
    string? ScriptRef,
    IReadOnlyList<BlueprintComponentDto> Components,
    IReadOnlyDictionary<string, string> Configuration,
    IReadOnlyList<BlueprintNodeDto> Children);

public sealed record BlueprintComponentDto(
    string Name,
    string Purpose,
    IReadOnlyDictionary<string, string> KeyProperties);

public sealed record DemoControlDto(
    string Keys,
    string Action);

public sealed record DemoParameterDto(
    string Key,
    string Label,
    double Min,
    double Max,
    double Step,
    double DefaultValue,
    string Unit);

public sealed record DashboardSummaryDto(
    int LanguageCount,
    int EngineCount,
    int MechanicCount,
    int BlueprintCount,
    int DemoCount,
    int TemplateCount,
    int SnippetCount,
    int BookmarkCount);

public sealed record CuratedResourceDto(
    string Slug,
    string AreaKey,
    string? ItemSlug,
    string Title,
    string Url,
    string Type,
    string Source,
    string Level,
    bool IsFree,
    string Description,
    string LastVerified);

public sealed record LearningPathStageDto(
    string Level,
    string Title,
    string Summary,
    IReadOnlyList<string> Steps);

public sealed record GlossaryTermDto(
    string Term,
    string Definition,
    string? FormulaOrSyntax);

public sealed record DiagnosticEntryDto(
    string Symptom,
    string RootCause,
    string Fix,
    string EngineOrScope);

public sealed record TemplateGuideDto(
    string TemplateSlug,
    IReadOnlyList<string> WhatsIncluded,
    IReadOnlyList<string> HowToRun,
    IReadOnlyList<string> CommonPitfalls);

public sealed record MechanicAdvisoryDto(
    string MechanicSlug,
    IReadOnlyList<string> WhenToUse,
    IReadOnlyList<string> WhenNotToUse,
    IReadOnlyList<string> PerformanceTips);

public sealed record AreaEnrichmentDto(
    string AreaKey,
    string Title,
    string Overview,
    IReadOnlyList<string> QuickStartChecklist,
    IReadOnlyList<string> CommonMistakes,
    IReadOnlyList<string> PerformanceTips,
    IReadOnlyList<GlossaryTermDto> Glossary,
    IReadOnlyList<LearningPathStageDto> LearningPath,
    IReadOnlyList<DiagnosticEntryDto> Diagnostics,
    IReadOnlyList<CodeExampleDto> ExtraCodeExamples,
    IReadOnlyList<ReferenceLinkDto> RelatedInternalLinks);

public interface IResourceCatalogService
{
    IReadOnlyList<CuratedResourceDto> GetAllResources();
    IReadOnlyList<CuratedResourceDto> GetResourcesForArea(string areaKey);
    IReadOnlyList<CuratedResourceDto> GetResourcesForItem(string itemSlug, string fallbackAreaKey);
    AreaEnrichmentDto GetAreaEnrichment(string areaKey);
    IReadOnlyList<LearningPathStageDto> GetItemLearningPath(string itemSlug, string fallbackAreaKey);
    MechanicAdvisoryDto GetMechanicAdvisory(string mechanicSlug);
    TemplateGuideDto GetTemplateGuide(string templateSlug);
}
