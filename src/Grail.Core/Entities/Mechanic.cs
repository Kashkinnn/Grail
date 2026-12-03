using Grail.Core.Enums;

namespace Grail.Core.Entities;

public sealed class Mechanic
{
    public int Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public DifficultyLevel Difficulty { get; set; }
    public string Description { get; set; } = string.Empty;
    public string ExpectedResult { get; set; } = string.Empty;
    public string InputConfiguration { get; set; } = string.Empty;
    public string ImplementationExplanation { get; set; } = string.Empty;
    public string CommonMistakesJson { get; set; } = "[]";
    public string VariationsJson { get; set; } = "[]";
    public string OfficialReferencesJson { get; set; } = "[]";
    public string? RelatedDemoSlug { get; set; }
    public string? RelatedBlueprintSlug { get; set; }
    public string TagsCsv { get; set; } = string.Empty;

    public ICollection<MechanicImplementation> Implementations { get; set; } = new List<MechanicImplementation>();
}

public sealed class MechanicImplementation
{
    public int Id { get; set; }
    public int MechanicId { get; set; }
    public Mechanic Mechanic { get; set; } = null!;

    public EngineKind Engine { get; set; }
    public LanguageKind Language { get; set; }
    public string EngineVersion { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string SceneHierarchyText { get; set; } = string.Empty;
    public string ComponentDescriptionsJson { get; set; } = "[]";
    public string SetupInstructions { get; set; } = string.Empty;
    public string CodeRaw { get; set; } = string.Empty;
}
