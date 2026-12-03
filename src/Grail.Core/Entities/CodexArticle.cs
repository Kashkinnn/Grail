using Grail.Core.Enums;

namespace Grail.Core.Entities;

public sealed class CodexArticle
{
    public int Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public CodexCategory Category { get; set; }
    public string SubCategory { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string OverviewMarkdown { get; set; } = string.Empty;
    public string SyntaxMarkdown { get; set; } = string.Empty;
    public string PatternsMarkdown { get; set; } = string.Empty;
    public string EngineIntegrationMarkdown { get; set; } = string.Empty;
    public string CodeExamplesJson { get; set; } = "[]";
    public string RelatedReferencesJson { get; set; } = "[]";
    public string RelatedMechanicsJson { get; set; } = "[]";
    public string? EngineVersion { get; set; }
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Beginner;
    public string TagsCsv { get; set; } = string.Empty;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
}
