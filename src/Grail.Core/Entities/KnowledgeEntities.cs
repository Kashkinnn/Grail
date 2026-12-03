using Grail.Core.Enums;

namespace Grail.Core.Entities;

public sealed class SceneBlueprint
{
    public int Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public EngineKind Engine { get; set; }
    public string EngineVersion { get; set; } = string.Empty;
    public string Archetype { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string HierarchyJson { get; set; } = "{}";
    public string RelatedMechanicSlug { get; set; } = string.Empty;
    public string RelatedCodeRefsJson { get; set; } = "[]";
}

public sealed class Demonstration
{
    public int Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public DifficultyLevel Difficulty { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string ControlsJson { get; set; } = "[]";
    public string ParametersJson { get; set; } = "[]";
    public string EngineCaveat { get; set; } = string.Empty;
    public string RelatedMechanicSlug { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

public sealed class ProjectTemplate
{
    public int Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public EngineKind Engine { get; set; }
    public LanguageKind Language { get; set; }
    public string EngineVersion { get; set; } = string.Empty;
    public DifficultyLevel Difficulty { get; set; }
    public string Description { get; set; } = string.Empty;
    public string SetupInstructions { get; set; } = string.Empty;
    public string Controls { get; set; } = string.Empty;
    public string AssetLicense { get; set; } = "MIT / CC0";
    public ValidationStatus ValidationStatus { get; set; }
    public string ValidationNote { get; set; } = string.Empty;
    public string FileTreeJson { get; set; } = "[]";
}

public sealed class CodeSnippet
{
    public int Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public EngineKind Engine { get; set; }
    public LanguageKind Language { get; set; }
    public string EngineVersion { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string SetupNotes { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CodeRaw { get; set; } = string.Empty;
    public string TagsCsv { get; set; } = string.Empty;
}

public sealed class Bookmark
{
    public int Id { get; set; }
    public EntityKind EntityKind { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

public sealed class RecentlyViewedItem
{
    public int Id { get; set; }
    public EntityKind EntityKind { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public DateTime ViewedUtc { get; set; } = DateTime.UtcNow;
}
