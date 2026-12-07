using Grail.Core.Entities;
using Grail.Core.Enums;
using Grail.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Grail.Infrastructure.Persistence.Seed;

public static class TemplatesSeedData
{
    public static IReadOnlyList<ProjectTemplate> GetAll() =>
    [
        new()
        {
            Slug = "godot-2d-platformer",
            Title = "Godot 2D Platformer",
            Engine = EngineKind.Godot,
            Language = LanguageKind.GDScript,
            EngineVersion = "Godot 4.3+",
            Difficulty = DifficultyLevel.Beginner,
            Description = "Complete Godot 4.3 2D platformer starter with coyote time, jump buffering, CharacterBody2D player scene, floor collision, and SVG icon.",
            SetupInstructions = "1. Extract the ZIP archive.\n2. Open Godot 4.3+ Project Manager -> Import -> select project.godot.\n3. Press F5 to run scenes/main.tscn.",
            Controls = "A / D: Move Left / Right | Space: Jump",
            AssetLicense = "MIT (code) / CC0 (SVG placeholder icon)",
            ValidationStatus = ValidationStatus.StructurallyVerified,
            ValidationNote = "Validated project.godot, .tscn res:// paths, and GDScript structure. Not executed inside Godot Editor binary in this environment.",
            FileTreeJson = """["project.godot","scenes/main.tscn","scenes/player.tscn","scripts/player_controller.gd","assets/icon.svg","README.md","LICENSE"]"""
        },
        new()
        {
            Slug = "unity-2d-platformer",
            Title = "Unity 2D Platformer",
            Engine = EngineKind.Unity,
            Language = LanguageKind.CSharp,
            EngineVersion = "Unity 2022.3 LTS / Unity 6",
            Difficulty = DifficultyLevel.Beginner,
            Description = "Unity 2D platformer starter with PlayerController2D.cs, assembly definition (.asmdef), Packages/manifest.json, and deterministic .meta GUIDs.",
            SetupInstructions = "1. Extract the ZIP archive.\n2. Open Unity Hub -> Add -> Add project from disk.\n3. Open the project, create a 2D scene, attach PlayerController2D to your Player GameObject with a Rigidbody2D.",
            Controls = "A / D or Arrows: Move | Space: Jump",
            AssetLicense = "MIT",
            ValidationStatus = ValidationStatus.StructurallyVerified,
            ValidationNote = "Validated .meta GUID uniqueness, .asmdef JSON, and C# syntax. Requires Unity Editor to import and play.",
            FileTreeJson = """["Packages/manifest.json","ProjectSettings/ProjectVersion.txt","Assets/Scripts/PlayerController2D.cs","Assets/Scripts/*.asmdef","README.md","LICENSE"]"""
        },
        new()
        {
            Slug = "godot-top-down",
            Title = "Godot Top-Down",
            Engine = EngineKind.Godot,
            Language = LanguageKind.GDScript,
            EngineVersion = "Godot 4.3+",
            Difficulty = DifficultyLevel.Beginner,
            Description = "Godot 4.3 top-down starter with normalized 8-way Input.get_vector movement, acceleration/friction tuning, and player/main scenes.",
            SetupInstructions = "1. Extract ZIP.\n2. Import project.godot in Godot 4.3+.\n3. Press F5 to run scenes/main.tscn.",
            Controls = "Arrow Keys / WASD (ui_*): 8-Directional Move",
            AssetLicense = "MIT / CC0",
            ValidationStatus = ValidationStatus.StructurallyVerified,
            ValidationNote = "Validated project.godot and .tscn res:// references. Not executed inside Godot Editor binary in this environment.",
            FileTreeJson = """["project.godot","scenes/main.tscn","scenes/player.tscn","scripts/top_down_controller.gd","assets/icon.svg","README.md","LICENSE"]"""
        },
        new()
        {
            Slug = "unity-top-down",
            Title = "Unity Top-Down",
            Engine = EngineKind.Unity,
            Language = LanguageKind.CSharp,
            EngineVersion = "Unity 2022.3 LTS / Unity 6",
            Difficulty = DifficultyLevel.Beginner,
            Description = "Unity 2D top-down starter with zero-gravity Rigidbody2D controller, normalized diagonal input, and deterministic .meta files.",
            SetupInstructions = "1. Extract ZIP.\n2. Add project from disk in Unity Hub.\n3. Attach TopDownController2D.cs to your Player GameObject.",
            Controls = "WASD / Arrows: 8-Directional Move",
            AssetLicense = "MIT",
            ValidationStatus = ValidationStatus.StructurallyVerified,
            ValidationNote = "Validated .meta GUID uniqueness, .asmdef JSON, and C# syntax. Requires Unity Editor.",
            FileTreeJson = """["Packages/manifest.json","ProjectSettings/ProjectVersion.txt","Assets/Scripts/TopDownController2D.cs","Assets/Scripts/*.asmdef","README.md","LICENSE"]"""
        },
        new()
        {
            Slug = "unity-third-person",
            Title = "Unity Third-Person",
            Engine = EngineKind.Unity,
            Language = LanguageKind.CSharp,
            EngineVersion = "Unity 2022.3 LTS / Unity 6",
            Difficulty = DifficultyLevel.Intermediate,
            Description = "Unity 3D third-person CharacterController starter with camera-relative movement and SmoothDampAngle rotation.",
            SetupInstructions = "1. Extract ZIP.\n2. Open in Unity Hub.\n3. Attach ThirdPersonMover.cs to a CharacterController GameObject and assign Main Camera.",
            Controls = "WASD: Camera-Relative Move",
            AssetLicense = "MIT",
            ValidationStatus = ValidationStatus.StructurallyVerified,
            ValidationNote = "Validated .meta GUID uniqueness and C# syntax. Requires Unity Editor.",
            FileTreeJson = """["Packages/manifest.json","ProjectSettings/ProjectVersion.txt","Assets/Scripts/ThirdPersonMover.cs","Assets/Scripts/*.asmdef","README.md","LICENSE"]"""
        },
        new()
        {
            Slug = "unreal-third-person",
            Title = "Unreal Third-Person",
            Engine = EngineKind.Unreal,
            Language = LanguageKind.Cpp,
            EngineVersion = "Unreal Engine 5.4",
            Difficulty = DifficultyLevel.Advanced,
            Description = "Unreal Engine 5.4 C++ module starter (.uproject, Target.cs, Build.cs, AGrailCharacter) with proper UHT .generated.h include ordering.",
            SetupInstructions = "1. Extract ZIP.\n2. Requires C++ Toolchain (Visual Studio 2022 on Windows, Xcode on macOS, or Rider).\n3. Right-click .uproject -> Generate Visual Studio project files, build Development Editor, then open in UE 5.4.",
            Controls = "WASD: MoveForward / MoveRight",
            AssetLicense = "MIT",
            ValidationStatus = ValidationStatus.StructurallyVerified,
            ValidationNote = "Requires C++ Toolchain & Unreal Engine 5.4 to compile; validated .uproject JSON, Build.cs/Target.cs, and UHT header order.",
            FileTreeJson = """["*.uproject","Source/*.Target.cs","Source/*Editor.Target.cs","Source/*/*.Build.cs","Source/*/GrailCharacter.h","Source/*/GrailCharacter.cpp","README.md","LICENSE"]"""
        },
        new()
        {
            Slug = "csharp-finite-state-machine",
            Title = "C# Finite State Machine",
            Engine = EngineKind.EngineAgnostic,
            Language = LanguageKind.CSharp,
            EngineVersion = ".NET 10 LTS",
            Difficulty = DifficultyLevel.Beginner,
            Description = "Zero-dependency, compile-ready .NET 10 C# Finite State Machine console project demonstrating IState, StateMachine, and Idle/Run/Jump transitions.",
            SetupInstructions = "1. Extract ZIP.\n2. Run `dotnet run` inside the extracted folder.",
            Controls = "Automated console state transition demo.",
            AssetLicense = "MIT",
            ValidationStatus = ValidationStatus.BuildVerified,
            ValidationNote = "Verified in CI with `dotnet build` on .NET 10 SDK.",
            FileTreeJson = """["*.csproj","Program.cs","IState.cs","StateMachine.cs","PlayerStates.cs","README.md","LICENSE"]"""
        },
        new()
        {
            Slug = "monogame-basic-project",
            Title = "MonoGame Basic Project",
            Engine = EngineKind.MonoGame,
            Language = LanguageKind.CSharp,
            EngineVersion = "MonoGame 3.8.2+ (.NET 10)",
            Difficulty = DifficultyLevel.Intermediate,
            Description = "Code-first MonoGame DesktopGL project with Game1 loop, keyboard 8-way movement, procedural 1x1 Texture2D sprite, and Content.mgcb.",
            SetupInstructions = "1. Extract ZIP.\n2. Run `dotnet restore` and `dotnet run` inside the extracted folder.",
            Controls = "WASD / Arrow Keys: Move | Escape: Exit",
            AssetLicense = "MIT",
            ValidationStatus = ValidationStatus.BuildVerified,
            ValidationNote = "Verified in CI with `dotnet build` using MonoGame.Framework.DesktopGL.",
            FileTreeJson = """["*.csproj","Program.cs","Game1.cs","Content/Content.mgcb","README.md","LICENSE"]"""
        }
    ];
}

public static class GrailDbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GrailDbContext>();
        var dbInfo = scope.ServiceProvider.GetRequiredService<IGrailDatabaseInfo>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<GrailDbContext>>();

        GrailDbContext seedDb = db;
        GrailDbContext? directDb = null;

        if (dbInfo.IsPostgres)
        {
            var settings = PostgresConnectionStringHelper.ResolveConnectionSettings(configuration);
            if (!string.Equals(settings.DirectConnectionString, settings.RuntimeConnectionString, StringComparison.Ordinal))
            {
                var directOptions = new DbContextOptionsBuilder<GrailDbContext>()
                    .UseNpgsql(settings.DirectConnectionString)
                    .Options;
                directDb = new GrailDbContext(directOptions);
                seedDb = directDb;
            }

            logger.LogInformation("Ensuring Supabase PostgreSQL schema and Row Level Security policies...");
            await PostgresSchemaInitializer.EnsureSchemaAndRlsAsync(seedDb, ct);
        }
        else
        {
            logger.LogInformation("Applying EF Core SQLite migrations...");
            await seedDb.Database.MigrateAsync(ct);
        }

        try
        {
            await UpsertCodexArticlesAsync(seedDb, ct);
            await UpsertMechanicsAsync(seedDb, ct);
            await UpsertBlueprintsAsync(seedDb, ct);
            await UpsertDemonstrationsAsync(seedDb, ct);
            await UpsertTemplatesAsync(seedDb, ct);
            await UpsertSnippetsAsync(seedDb, ct);

            await seedDb.SaveChangesAsync(ct);
            logger.LogInformation("Synchronized THE GRAIL knowledge base ({Provider}).", dbInfo.ProviderDisplayName);
        }
        finally
        {
            if (directDb is not null)
                await directDb.DisposeAsync();
        }

        // Ensure full-text search index is populated (including curated resources)
        var searchIndexer = scope.ServiceProvider.GetRequiredService<ISearchIndexer>();
        await searchIndexer.RebuildIndexAsync(ct);
        logger.LogInformation("{SearchEngine} global search index ready.", dbInfo.SearchDisplayName);
    }

    private static async Task UpsertCodexArticlesAsync(GrailDbContext db, CancellationToken ct)
    {
        var existing = await db.CodexArticles.ToListAsync(ct);
        foreach (var seed in CodexSeedData.GetAll())
        {
            var match = existing.FirstOrDefault(x => x.Category == seed.Category && x.Slug == seed.Slug);
            if (match is null)
            {
                db.CodexArticles.Add(seed);
            }
            else
            {
                match.SubCategory = seed.SubCategory;
                match.Title = seed.Title;
                match.Summary = seed.Summary;
                match.OverviewMarkdown = seed.OverviewMarkdown;
                match.SyntaxMarkdown = seed.SyntaxMarkdown;
                match.PatternsMarkdown = seed.PatternsMarkdown;
                match.EngineIntegrationMarkdown = seed.EngineIntegrationMarkdown;
                match.CodeExamplesJson = seed.CodeExamplesJson;
                match.RelatedReferencesJson = seed.RelatedReferencesJson;
                match.RelatedMechanicsJson = seed.RelatedMechanicsJson;
                match.EngineVersion = seed.EngineVersion;
                match.Difficulty = seed.Difficulty;
                match.TagsCsv = seed.TagsCsv;
            }
        }
    }

    private static async Task UpsertMechanicsAsync(GrailDbContext db, CancellationToken ct)
    {
        var existing = await db.Mechanics.Include(m => m.Implementations).ToListAsync(ct);
        foreach (var seed in MechanicsSeedData.GetAll())
        {
            var match = existing.FirstOrDefault(x => x.Slug == seed.Slug);
            if (match is null)
            {
                db.Mechanics.Add(seed);
                continue;
            }

            match.Title = seed.Title;
            match.Category = seed.Category;
            match.Difficulty = seed.Difficulty;
            match.Description = seed.Description;
            match.ExpectedResult = seed.ExpectedResult;
            match.InputConfiguration = seed.InputConfiguration;
            match.ImplementationExplanation = seed.ImplementationExplanation;
            match.CommonMistakesJson = seed.CommonMistakesJson;
            match.VariationsJson = seed.VariationsJson;
            match.OfficialReferencesJson = seed.OfficialReferencesJson;
            match.RelatedDemoSlug = seed.RelatedDemoSlug;
            match.RelatedBlueprintSlug = seed.RelatedBlueprintSlug;
            match.TagsCsv = seed.TagsCsv;

            foreach (var impl in seed.Implementations)
            {
                var exImpl = match.Implementations.FirstOrDefault(i => i.Engine == impl.Engine);
                if (exImpl is null)
                {
                    match.Implementations.Add(new MechanicImplementation
                    {
                        Engine = impl.Engine,
                        Language = impl.Language,
                        EngineVersion = impl.EngineVersion,
                        FileName = impl.FileName,
                        SceneHierarchyText = impl.SceneHierarchyText,
                        ComponentDescriptionsJson = impl.ComponentDescriptionsJson,
                        SetupInstructions = impl.SetupInstructions,
                        CodeRaw = impl.CodeRaw
                    });
                }
                else
                {
                    exImpl.Language = impl.Language;
                    exImpl.EngineVersion = impl.EngineVersion;
                    exImpl.FileName = impl.FileName;
                    exImpl.SceneHierarchyText = impl.SceneHierarchyText;
                    exImpl.ComponentDescriptionsJson = impl.ComponentDescriptionsJson;
                    exImpl.SetupInstructions = impl.SetupInstructions;
                    exImpl.CodeRaw = impl.CodeRaw;
                }
            }
        }
    }

    private static async Task UpsertBlueprintsAsync(GrailDbContext db, CancellationToken ct)
    {
        var existing = await db.SceneBlueprints.ToDictionaryAsync(x => x.Slug, ct);
        foreach (var seed in BlueprintsAndDemosSeedData.GetBlueprints())
        {
            if (!existing.TryGetValue(seed.Slug, out var match))
            {
                db.SceneBlueprints.Add(seed);
            }
            else
            {
                match.Title = seed.Title;
                match.Engine = seed.Engine;
                match.EngineVersion = seed.EngineVersion;
                match.Archetype = seed.Archetype;
                match.Description = seed.Description;
                match.HierarchyJson = seed.HierarchyJson;
                match.RelatedMechanicSlug = seed.RelatedMechanicSlug;
                match.RelatedCodeRefsJson = seed.RelatedCodeRefsJson;
            }
        }
    }

    private static async Task UpsertDemonstrationsAsync(GrailDbContext db, CancellationToken ct)
    {
        var existing = await db.Demonstrations.ToDictionaryAsync(x => x.Slug, ct);
        foreach (var seed in BlueprintsAndDemosSeedData.GetDemonstrations())
        {
            if (!existing.TryGetValue(seed.Slug, out var match))
            {
                db.Demonstrations.Add(seed);
            }
            else
            {
                match.Title = seed.Title;
                match.Category = seed.Category;
                match.Difficulty = seed.Difficulty;
                match.Summary = seed.Summary;
                match.ControlsJson = seed.ControlsJson;
                match.ParametersJson = seed.ParametersJson;
                match.EngineCaveat = seed.EngineCaveat;
                match.RelatedMechanicSlug = seed.RelatedMechanicSlug;
                match.SortOrder = seed.SortOrder;
            }
        }
    }

    private static async Task UpsertTemplatesAsync(GrailDbContext db, CancellationToken ct)
    {
        var existing = await db.ProjectTemplates.ToDictionaryAsync(x => x.Slug, ct);
        foreach (var seed in TemplatesSeedData.GetAll())
        {
            if (!existing.TryGetValue(seed.Slug, out var match))
            {
                db.ProjectTemplates.Add(seed);
            }
            else
            {
                match.Title = seed.Title;
                match.Engine = seed.Engine;
                match.Language = seed.Language;
                match.EngineVersion = seed.EngineVersion;
                match.Difficulty = seed.Difficulty;
                match.Description = seed.Description;
                match.SetupInstructions = seed.SetupInstructions;
                match.Controls = seed.Controls;
                match.AssetLicense = seed.AssetLicense;
                match.ValidationStatus = seed.ValidationStatus;
                match.ValidationNote = seed.ValidationNote;
                match.FileTreeJson = seed.FileTreeJson;
            }
        }
    }

    private static async Task UpsertSnippetsAsync(GrailDbContext db, CancellationToken ct)
    {
        var existing = await db.CodeSnippets.ToDictionaryAsync(x => x.Slug, ct);
        var now = DateTime.UtcNow;
        foreach (var seed in BlueprintsAndDemosSeedData.GetSnippets())
        {
            if (!existing.TryGetValue(seed.Slug, out var match))
            {
                seed.IsUserCreated = false;
                seed.OwnerKey = "system";
                seed.CreatedUtc = now;
                seed.UpdatedUtc = now;
                db.CodeSnippets.Add(seed);
            }
            else if (!match.IsUserCreated)
            {
                match.Title = seed.Title;
                match.Category = seed.Category;
                match.Engine = seed.Engine;
                match.Language = seed.Language;
                match.EngineVersion = seed.EngineVersion;
                match.FileName = seed.FileName;
                match.SetupNotes = seed.SetupNotes;
                match.Description = seed.Description;
                match.CodeRaw = seed.CodeRaw;
                match.TagsCsv = seed.TagsCsv;
                match.OwnerKey = "system";
                match.UpdatedUtc = now;
            }
        }
    }
}
