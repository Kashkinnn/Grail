namespace Grail.Core.Enums;

public enum CodexCategory
{
    Language = 0,
    Engine = 1,
    Graphics = 2,
    Mathematics = 3,
    Architecture = 4,
    DesignPattern = 5,
    Debugging = 6
}

public enum DifficultyLevel
{
    Beginner = 0,
    Intermediate = 1,
    Advanced = 2
}

public enum EngineKind
{
    EngineAgnostic = 0,
    Unity = 1,
    Godot = 2,
    Unreal = 3,
    MonoGame = 4
}

public enum LanguageKind
{
    CSharp = 0,
    Cpp = 1,
    GDScript = 2,
    Lua = 3,
    JavaScript = 4,
    Python = 5,
    GLSL = 6
}

public enum ValidationStatus
{
    BuildVerified = 0,
    StructurallyVerified = 1,
    TemplateOnly = 2
}

public enum EntityKind
{
    CodexArticle = 0,
    Mechanic = 1,
    SceneBlueprint = 2,
    Demonstration = 3,
    ProjectTemplate = 4,
    CodeSnippet = 5,
    Resource = 6
}
