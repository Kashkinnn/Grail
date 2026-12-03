using Grail.Core.Entities;
using Grail.Core.Enums;

namespace Grail.Infrastructure.Persistence.Seed;

public static class CodexSeedData
{
    public static IReadOnlyList<CodexArticle> GetAll() =>
    [
        // ================= 7 PROGRAMMING LANGUAGES =================
        new()
        {
            Slug = "csharp",
            Category = CodexCategory.Language,
            SubCategory = "C#",
            Title = "C# for Game Development",
            Summary = "Strongly-typed, managed OOP/data-oriented language powering Unity, Godot (.NET), and MonoGame.",
            Difficulty = DifficultyLevel.Beginner,
            TagsCsv = "csharp,unity,godot,monogame,dotnet",
            OverviewMarkdown = """
                C# is the primary scripting language for **Unity**, **MonoGame**, and **Godot 4 (.NET)**. Modern .NET 10 and Unity's IL2CPP/Burst backends give C# predictable performance when allocation discipline is respected.

                ### Why Game Developers Choose C#
                - **Memory safety with value types:** `struct`, `Span<T>`, and `stackalloc` eliminate heap allocations in hot update loops.
                - **Rich tooling:** Strong static analysis, IDE refactoring, and fast iteration.
                - **Cross-engine portability:** Core gameplay math and state machines can be shared across Unity, Godot, and MonoGame.
                """,
            SyntaxMarkdown = """
                ```csharp
                // Value-type struct avoids GC heap allocations in Update()
                public readonly record struct DamageInfo(float Amount, Vector2 Knockback, bool IsCritical);

                public sealed class PlayerStats
                {
                    public float MaxHealth { get; init; } = 100f;
                    public float CurrentHealth { get; private set; } = 100f;

                    public event Action<float, float>? OnHealthChanged;

                    public void ApplyDamage(in DamageInfo info)
                    {
                        CurrentHealth = Math.Clamp(CurrentHealth - info.Amount, 0f, MaxHealth);
                        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
                    }
                }
                ```
                """,
            PatternsMarkdown = """
                - **Zero-Allocation Loops:** Avoid LINQ, `foreach` over non-struct enumerators, and closure captures inside `Update()` / `_Process()`.
                - **Events & Decoupling:** Use `event Action<T>` or C# interfaces (`IDamageable`) rather than tight `GetComponent` coupling.
                - **Object Pooling:** Pre-allocate projectiles and particles using `Queue<T>` or Unity's `ObjectPool<T>`.
                """,
            EngineIntegrationMarkdown = """
                - **Unity:** Scripts inherit `MonoBehaviour`; physics runs in `FixedUpdate()`, input/render in `Update()`.
                - **Godot 4 (.NET):** Scripts inherit `Node` / `CharacterBody2D`; override `_Ready()` and `_PhysicsProcess(double delta)`.
                - **MonoGame:** Game loop inherits `Microsoft.Xna.Framework.Game`; override `Update(GameTime)` and `Draw(GameTime)`.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Frame-Rate Independent Smooth Damp",
                    "Language": "C#",
                    "Engine": "EngineAgnostic",
                    "EngineVersion": ".NET 10 / C# 14",
                    "FileName": "MathHelpers.cs",
                    "SetupNotes": "Works in Unity, Godot, or MonoGame.",
                    "Code": "public static float ExpDecay(float current, float target, float decay, float dt)\n{\n    return target + (current - target) * MathF.Exp(-decay * dt);\n}"
                  },
                  {
                    "Title": "Zero-Allocation Spatial Query with Span<T>",
                    "Language": "C#",
                    "Engine": "EngineAgnostic",
                    "EngineVersion": ".NET 10 / C# 14",
                    "FileName": "BroadphaseQuery.cs",
                    "SetupNotes": "Uses stackalloc / Span<int> to query overlapping entity IDs without heap allocations per frame.",
                    "Code": "public static int CollectWithinRadius(ReadOnlySpan<Vector2> positions, Vector2 origin, float radius, Span<int> results)\n{\n    float rSq = radius * radius;\n    int count = 0;\n    for (int i = 0; i < positions.Length && count < results.Length; i++)\n    {\n        if (Vector2.DistanceSquared(positions[i], origin) <= rSq)\n            results[count++] = i;\n    }\n    return count;\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """
                [
                  { "Title": "Microsoft C# Documentation", "Url": "https://learn.microsoft.com/en-us/dotnet/csharp/", "Source": "Microsoft Learn" },
                  { "Title": "Godot C# Basics", "Url": "https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/c_sharp_basics.html", "Source": "Godot Docs" }
                ]
                """,
            RelatedMechanicsJson = """["2d-platformer-movement","finite-state-machine","health-and-damage"]"""
        },
        new()
        {
            Slug = "cpp",
            Category = CodexCategory.Language,
            SubCategory = "C++",
            Title = "C++ for Unreal & Custom Engines",
            Summary = "Deterministic systems language with manual memory control, powering Unreal Engine 5 and AAA engines.",
            Difficulty = DifficultyLevel.Advanced,
            TagsCsv = "cpp,unreal,memory,pointers,performance",
            OverviewMarkdown = """
                C++ is the industry standard for high-performance game engines, notably **Unreal Engine 5** and custom SDL/Vulkan/DirectX engines. It offers deterministic destruction (RAII), cache-friendly contiguous memory (`std::vector`, `TArray`), and zero garbage-collection pauses.
                """,
            SyntaxMarkdown = """
                ```cpp
                // Unreal Engine UCLASS header pattern
                #pragma once
                #include "CoreMinimal.h"
                #include "GameFramework/Actor.h"
                #include "HealthComponent.generated.h" // Always last include!

                UCLASS(ClassGroup=(Custom), meta=(BlueprintSpawnableComponent))
                class MYGAME_API UHealthComponent : public UActorComponent
                {
                    GENERATED_BODY()
                public:
                    UPROPERTY(EditAnywhere, BlueprintReadOnly, Category="Health")
                    float MaxHealth = 100.f;

                    UFUNCTION(BlueprintCallable, Category="Health")
                    void ApplyDamage(float Amount);
                };
                ```
                """,
            PatternsMarkdown = """
                - **RAII & Smart Pointers:** Prefer `std::unique_ptr` / `TUniquePtr` for sole ownership and `TWeakObjectPtr` for non-owning references to UObjects.
                - **Const Correctness & Pass-by-Ref:** Pass `const FVector&` instead of copying structs.
                - **Data Locality:** Keep hot entities in contiguous arrays to maximize CPU cache hits.
                """,
            EngineIntegrationMarkdown = """
                - **Unreal Engine 5:** Uses Unreal Header Tool (UHT) macros (`UCLASS`, `UPROPERTY`, `UFUNCTION`) for reflection, Blueprint exposure, and garbage collection of `UObject` derivatives.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Unreal Safe Weak Pointer Check",
                    "Language": "C++",
                    "Engine": "Unreal",
                    "EngineVersion": "UE 5.4+",
                    "FileName": "TargetTracker.cpp",
                    "SetupNotes": "Include CoreMinimal.h; avoids dangling UObject pointers.",
                    "Code": "if (AActor* Target = WeakTarget.Get())\n{\n    FVector Dir = (Target->GetActorLocation() - GetActorLocation()).GetSafeNormal();\n}"
                  },
                  {
                    "Title": "Contiguous Struct-of-Arrays Integration",
                    "Language": "C++",
                    "Engine": "EngineAgnostic",
                    "EngineVersion": "C++20",
                    "FileName": "ParticleStepper.cpp",
                    "SetupNotes": "Keeps hot particle transforms linear in CPU L1 cache.",
                    "Code": "void StepPositions(std::vector<float>& x, std::vector<float>& vx, float dt)\n{\n    const std::size_t n = x.size();\n    for (std::size_t i = 0; i < n; ++i)\n        x[i] += vx[i] * dt;\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """
                [
                  { "Title": "Unreal Engine C++ Programming Guide", "Url": "https://dev.epicgames.com/documentation/en-us/unreal-engine/programming-with-cplusplus-in-unreal-engine", "Source": "Epic Games" }
                ]
                """,
            RelatedMechanicsJson = """["3d-third-person-movement","projectile-system"]"""
        },
        new()
        {
            Slug = "gdscript",
            Category = CodexCategory.Language,
            SubCategory = "GDScript",
            Title = "GDScript (Godot 4)",
            Summary = "Python-inspired, tightly integrated scripting language built specifically for Godot Engine.",
            Difficulty = DifficultyLevel.Beginner,
            TagsCsv = "gdscript,godot,signals,nodes",
            OverviewMarkdown = """
                GDScript is Godot's first-class scripting language, designed for rapid iteration, minimal boilerplate, and native `Vector2`/`Vector3`/`Signal` types. Godot 4 adds static typing with performance gains and editor autocomplete.
                """,
            SyntaxMarkdown = """
                ```gdscript
                class_name PlayerHealth
                extends Node

                signal health_changed(current: float, maximum: float)
                signal died

                @export var max_health: float = 100.0
                var _current_health: float

                func _ready() -> void:
                    _current_health = max_health

                func take_damage(amount: float) -> void:
                    _current_health = max(_current_health - amount, 0.0)
                    health_changed.emit(_current_health, max_health)
                    if _current_health <= 0.0:
                        died.emit()
                ```
                """,
            PatternsMarkdown = """
                - **Call Down, Signal Up:** Parent nodes call methods on children; children emit `signal`s upward to decouple scenes.
                - **Static Typing:** Always annotate parameters and return types (`-> void`, `: float`) to catch bugs at parse time.
                - **Node Caching:** Use `@onready var sprite: Sprite2D = $Sprite2D` instead of calling `get_node()` every frame.
                """,
            EngineIntegrationMarkdown = """
                - **Lifecycle:** `_enter_tree()`, `_ready()`, `_process(delta)` (render frame), `_physics_process(delta)` (fixed 60Hz tick).
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Typed Signal & Export Pattern",
                    "Language": "GDScript",
                    "Engine": "Godot",
                    "EngineVersion": "Godot 4.3+",
                    "FileName": "coin.gd",
                    "SetupNotes": "Attach to Area2D; connect body_entered in _ready.",
                    "Code": "extends Area2D\nsignal collected(value: int)\n@export var value: int = 1\n\nfunc _ready() -> void:\n    body_entered.connect(func(body: Node2D) -> void:\n        if body.is_in_group(\"player\"):\n            collected.emit(value)\n            queue_free()\n    )"
                  },
                  {
                    "Title": "Typed Resource Stats Container",
                    "Language": "GDScript",
                    "Engine": "Godot",
                    "EngineVersion": "Godot 4.3+",
                    "FileName": "weapon_stats.gd",
                    "SetupNotes": "Create .tres inspector assets inheriting this custom Resource class.",
                    "Code": "class_name WeaponStats\nextends Resource\n\n@export var display_name: String = \"Blade\"\n@export var damage: float = 24.0\n@export var cooldown_sec: float = 0.25"
                  }
                ]
                """,
            RelatedReferencesJson = """
                [
                  { "Title": "GDScript Reference", "Url": "https://docs.godotengine.org/en/stable/tutorials/scripting/gdscript/gdscript_basics.html", "Source": "Godot Docs" }
                ]
                """,
            RelatedMechanicsJson = """["2d-platformer-movement","2d-top-down-movement","enemy-patrol-and-chase"]"""
        },
        new()
        {
            Slug = "lua",
            Category = CodexCategory.Language,
            SubCategory = "Lua",
            Title = "Lua for LÖVE2D, Roblox & Modding",
            Summary = "Lightweight, embeddable scripting language ubiquitous in LÖVE2D, Defold, Roblox (Luau), and game modding.",
            Difficulty = DifficultyLevel.Beginner,
            TagsCsv = "lua,love2d,defold,scripting,modding",
            OverviewMarkdown = """
                Lua is a fast, minimal scripting language with a tiny runtime footprint (~250 KB), making it the top choice for **LÖVE2D**, **Defold**, **Roblox (Luau)**, and C/C++ game modding APIs.
                """,
            SyntaxMarkdown = """
                ```lua
                local Player = {}
                Player.__index = Player

                function Player.new(x, y)
                    return setmetatable({ x = x, y = y, speed = 220 }, Player)
                end

                function Player:update(dt)
                    local dx = 0
                    if love.keyboard.isDown("d") then dx = dx + 1 end
                    if love.keyboard.isDown("a") then dx = dx - 1 end
                    self.x = self.x + dx * self.speed * dt
                end
                ```
                """,
            PatternsMarkdown = """
                - **Tables as Everything:** Arrays, dictionaries, modules, and OOP prototypes (via `metatable` `__index`) all use Lua tables.
                - **Local Variables:** Always use `local` for speed; global lookups hit the `_G` hash table.
                """,
            EngineIntegrationMarkdown = """
                - **LÖVE2D:** Implements `love.load()`, `love.update(dt)`, and `love.draw()`.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "LÖVE2D Fixed-Step Diagonal Movement",
                    "Language": "Lua",
                    "Engine": "EngineAgnostic",
                    "EngineVersion": "Lua 5.4 / LÖVE 11.5",
                    "FileName": "player.lua",
                    "SetupNotes": "Uses local bindings and normalizes diagonal axes before scaling speed.",
                    "Code": "local function movePlayer(p, isDown, dt)\n    local dx = (isDown(\"d\") and 1 or 0) - (isDown(\"a\") and 1 or 0)\n    local dy = (isDown(\"s\") and 1 or 0) - (isDown(\"w\") and 1 or 0)\n    local len = math.sqrt(dx * dx + dy * dy)\n    if len > 0 then\n        p.x = p.x + (dx / len) * p.speed * dt\n        p.y = p.y + (dy / len) * p.speed * dt\n    end\nend"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"Lua 5.4 Reference Manual","Url":"https://www.lua.org/manual/5.4/","Source":"Lua.org"}]""",
            RelatedMechanicsJson = """["2d-top-down-movement"]"""
        },
        new()
        {
            Slug = "javascript",
            Category = CodexCategory.Language,
            SubCategory = "JavaScript",
            Title = "JavaScript & HTML5 Canvas / WebGL",
            Summary = "Browser-native language for 60fps HTML5 Canvas prototypes, Phaser, PixiJS, and Three.js.",
            Difficulty = DifficultyLevel.Beginner,
            TagsCsv = "javascript,canvas,webgl,browser,html5",
            OverviewMarkdown = """
                JavaScript (ES2022+) powers instant-play web games, playable prototypes (like THE GRAIL's interactive demos), and engines such as **Phaser**, **PixiJS**, and **Three.js** using `requestAnimationFrame`.
                """,
            SyntaxMarkdown = """
                ```javascript
                let lastTime = performance.now();
                function frame(now) {
                    const dt = Math.min((now - lastTime) / 1000, 0.05); // Clamp dt!
                    lastTime = now;
                    update(dt);
                    render(ctx);
                    requestAnimationFrame(frame);
                }
                requestAnimationFrame(frame);
                ```
                """,
            PatternsMarkdown = """
                - **Delta-Time Clamping:** Always clamp `dt` (e.g., `Math.min(dt, 0.05)`) so tab-switching doesn't teleport physics bodies through walls.
                - **DPR Scaling:** Multiply `canvas.width` by `window.devicePixelRatio` for crisp Retina/HiDPI rendering.
                """,
            EngineIntegrationMarkdown = """
                - Used directly in THE GRAIL's zero-latency `<canvas>` demonstration sandbox.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "HiDPI Canvas Loop with Delta Clamping",
                    "Language": "JavaScript",
                    "Engine": "HTML5Canvas",
                    "EngineVersion": "ES2022+",
                    "FileName": "loop.js",
                    "SetupNotes": "Call resizeCanvas() on ResizeObserver or window resize to keep Retina sharpness.",
                    "Code": "const canvas = document.querySelector(\"canvas\");\nconst ctx = canvas.getContext(\"2d\");\nfunction resizeCanvas() {\n    const dpr = Math.min(window.devicePixelRatio || 1, 2);\n    canvas.width = Math.floor(canvas.clientWidth * dpr);\n    canvas.height = Math.floor(canvas.clientHeight * dpr);\n    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);\n}\nlet prev = performance.now();\nfunction frame(now) {\n    const dt = Math.min((now - prev) / 1000, 0.05);\n    prev = now;\n    update(dt);\n    draw(ctx);\n    requestAnimationFrame(frame);\n}\nresizeCanvas();\nrequestAnimationFrame(frame);"
                  },
                  {
                    "Title": "Zero-Allocation Keyboard Action Map",
                    "Language": "JavaScript",
                    "Engine": "HTML5Canvas",
                    "EngineVersion": "ES2022+",
                    "FileName": "input.js",
                    "SetupNotes": "Reuses a Set of pressed codes so frame polling creates zero GC pressure.",
                    "Code": "const held = new Set();\nwindow.addEventListener(\"keydown\", (e) => { if (!e.repeat) held.add(e.code); });\nwindow.addEventListener(\"keyup\", (e) => held.delete(e.code));\nexport function axis(neg, pos) {\n    return (held.has(pos) ? 1 : 0) - (held.has(neg) ? 1 : 0);\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"MDN Canvas API","Url":"https://developer.mozilla.org/en-US/docs/Web/API/Canvas_API","Source":"MDN"},{"Title":"MDN JavaScript Guide","Url":"https://developer.mozilla.org/en-US/docs/Web/JavaScript/Guide","Source":"MDN"}]""",
            RelatedMechanicsJson = """["2d-platformer-movement","finite-state-machine"]"""
        },
        new()
        {
            Slug = "python",
            Category = CodexCategory.Language,
            SubCategory = "Python",
            Title = "Python for Pygame & Tooling",
            Summary = "Rapid prototyping with Pygame and indispensable pipeline/build automation for Blender & asset tools.",
            Difficulty = DifficultyLevel.Beginner,
            TagsCsv = "python,pygame,tooling,blender,automation",
            OverviewMarkdown = """
                Python excels at **asset pipeline automation** (Blender Python API, texture packers, level validators) and 2D learning/game-jam prototypes with **Pygame-ce**.
                """,
            SyntaxMarkdown = """
                ```python
                import pygame

                clock = pygame.time.Clock()
                pos = pygame.Vector2(100, 100)
                running = True
                while running:
                    dt = clock.tick(60) / 1000.0
                    for event in pygame.event.get():
                        if event.type == pygame.QUIT:
                            running = False
                    keys = pygame.key.get_pressed()
                    move = pygame.Vector2(keys[pygame.K_d] - keys[pygame.K_a], keys[pygame.K_s] - keys[pygame.K_w])
                    if move.length_squared() > 0:
                        pos += move.normalize() * 240 * dt
                ```
                """,
            PatternsMarkdown = """
                - **Vector Normalization:** Always normalize diagonal movement vectors so diagonal speed doesn't become `1.414x` faster.
                """,
            EngineIntegrationMarkdown = """
                - **Blender:** `bpy` module automates mesh export, LODs, and collision hull naming.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Pygame-CE Normalized Movement Loop",
                    "Language": "Python",
                    "Engine": "Pygame",
                    "EngineVersion": "Python 3.12 / Pygame-ce",
                    "FileName": "main.py",
                    "SetupNotes": "Normalizes diagonal input and clamps frame delta to avoid tunneling after window drags.",
                    "Code": "import pygame\npygame.init()\nscreen = pygame.display.set_mode((960, 540))\nclock = pygame.time.Clock()\npos = pygame.Vector2(480, 270)\nrunning = True\nwhile running:\n    dt = min(clock.tick(60) / 1000.0, 0.05)\n    for event in pygame.event.get():\n        if event.type == pygame.QUIT:\n            running = False\n    keys = pygame.key.get_pressed()\n    axis = pygame.Vector2(keys[pygame.K_d] - keys[pygame.K_a], keys[pygame.K_s] - keys[pygame.K_w])\n    if axis.length_squared() > 0:\n        pos += axis.normalize() * 260.0 * dt\n    screen.fill((12, 12, 16))\n    pygame.draw.circle(screen, (0, 153, 255), pos, 14)\n    pygame.display.flip()"
                  },
                  {
                    "Title": "Asset Atlas Dimension Validator",
                    "Language": "Python",
                    "Engine": "EngineAgnostic",
                    "EngineVersion": "Python 3.12+",
                    "FileName": "validate_assets.py",
                    "SetupNotes": "Run in CI before builds to catch oversized or odd-dimension sprite sheets.",
                    "Code": "from pathlib import Path\nimport json\n\ndef check_manifests(root: Path) -> list[str]:\n    errors = []\n    for path in root.rglob(\"*.json\"):\n        data = json.loads(path.read_text(encoding=\"utf-8\"))\n        if data.get(\"width\", 0) > 4096 or data.get(\"height\", 0) > 4096:\n            errors.append(f\"{path.name}: exceeds 4096px atlas budget\")\n    return errors"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"Pygame-CE Docs","Url":"https://pyga.me/docs/","Source":"Pygame Community"},{"Title":"Python 3 Docs","Url":"https://docs.python.org/3/","Source":"Python Software Foundation"}]""",
            RelatedMechanicsJson = """["2d-top-down-movement"]"""
        },
        new()
        {
            Slug = "glsl",
            Category = CodexCategory.Language,
            SubCategory = "GLSL",
            Title = "GLSL Shader Language",
            Summary = "GPU shading language for vertex transforms, fragment lighting, post-processing, and Godot/MonoGame shaders.",
            Difficulty = DifficultyLevel.Intermediate,
            TagsCsv = "glsl,shaders,gpu,rendering,graphics",
            OverviewMarkdown = """
                GLSL (OpenGL Shading Language) executes massively in parallel on the GPU across **vertex** and **fragment** stages. Godot's `.gdshader` syntax is directly modeled on GLSL ES 3.0.
                """,
            SyntaxMarkdown = """
                ```glsl
                // Hit-flash fragment shader (GLSL / Godot-style)
                uniform sampler2D u_texture;
                uniform float u_flash_amount; // 0.0 to 1.0
                varying vec2 v_uv;

                void main() {
                    vec4 tex = texture2D(u_texture, v_uv);
                    vec3 flashed = mix(tex.rgb, vec3(1.0, 1.0, 1.0), u_flash_amount);
                    gl_FragColor = vec4(flashed, tex.a);
                }
                ```
                """,
            PatternsMarkdown = """
                - **Branchless Math:** Prefer `mix()`, `step()`, and `smoothstep()` over `if/else` in fragment shaders to avoid warp divergence.
                """,
            EngineIntegrationMarkdown = """
                - **Godot 4:** Uses `shader_type canvas_item;` or `spatial;` with `fragment()` and `COLOR`.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "2D Hit-Flash & Dissolve Fragment Shader",
                    "Language": "GLSL",
                    "Engine": "Godot",
                    "EngineVersion": "GLSL ES 3.0 / Godot 4",
                    "FileName": "hit_flash.gdshader",
                    "SetupNotes": "Animate flash_amount from 1.0 to 0.0 over 0.12s when a damage signal fires.",
                    "Code": "shader_type canvas_item;\nuniform float flash_amount : hint_range(0.0, 1.0) = 0.0;\nuniform vec4 flash_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);\n\nvoid fragment() {\n    vec4 tex = texture(TEXTURE, UV);\n    vec3 rgb = mix(tex.rgb, flash_color.rgb, flash_amount);\n    COLOR = vec4(rgb, tex.a);\n}"
                  },
                  {
                    "Title": "Anti-Aliased 2D Signed Distance Circle",
                    "Language": "GLSL",
                    "Engine": "EngineAgnostic",
                    "EngineVersion": "GLSL 330+",
                    "FileName": "sdf_circle.frag",
                    "SetupNotes": "Uses fwidth() for resolution-independent smooth edges without MSAA.",
                    "Code": "#version 330 core\nin vec2 v_uv;\nout vec4 FragColor;\nuniform float u_radius;\n\nvoid main() {\n    float d = length(v_uv - 0.5) - u_radius;\n    float aa = max(fwidth(d), 0.001);\n    float alpha = 1.0 - smoothstep(-aa, aa, d);\n    FragColor = vec4(1.0, 1.0, 1.0, alpha);\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"The Book of Shaders","Url":"https://thebookofshaders.com/","Source":"The Book of Shaders"},{"Title":"Inigo Quilez 2D SDFs","Url":"https://iquilezles.org/articles/distfunctions2d/","Source":"Inigo Quilez"}]""",
            RelatedMechanicsJson = """["health-and-damage"]"""
        },

        // ================= 4 GAME ENGINES =================
        new()
        {
            Slug = "unity",
            Category = CodexCategory.Engine,
            SubCategory = "Unity",
            Title = "Unity Engine (2022.3 LTS / Unity 6)",
            Summary = "Component-based C# engine for 2D, 3D, mobile, and cross-platform games.",
            EngineVersion = "2022.3 LTS / Unity 6",
            Difficulty = DifficultyLevel.Beginner,
            TagsCsv = "unity,csharp,prefabs,monobehaviour,urp",
            OverviewMarkdown = """
                Unity uses a **GameObject + Component** composition model. Behavior is attached via `MonoBehaviour` scripts, assets are referenced through `.meta` GUIDs, and reusable templates are stored as **Prefabs**.
                """,
            SyntaxMarkdown = """
                ### Core Lifecycle Order
                1. `Awake()` — Initialize self-references (`GetComponent<T>()`).
                2. `OnEnable()` — Subscribe to events.
                3. `Start()` — Initialize cross-object references.
                4. `FixedUpdate()` — Deterministic physics step (default 50Hz / `0.02s`).
                5. `Update()` — Per-frame input, timers, and non-physics logic.
                6. `LateUpdate()` — Camera follow after target movement settles.
                """,
            PatternsMarkdown = """
                - **Cache Components:** Call `GetComponent<T>()` once in `Awake()`, never in `Update()`.
                - **Use `CompareTag("Player")`:** Avoid `gameObject.tag == "Player"` which allocates a managed string.
                """,
            EngineIntegrationMarkdown = """
                - Always commit `.meta` files alongside scripts and folders in Git so scene/prefab GUID links never break.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Cached Component & FixedUpdate Motor",
                    "Language": "CSharp",
                    "Engine": "Unity",
                    "EngineVersion": "Unity 2022.3 LTS / Unity 6",
                    "FileName": "PlayerMotor2D.cs",
                    "SetupNotes": "Caches Rigidbody2D in Awake() and applies movement cleanly in FixedUpdate().",
                    "Code": "using UnityEngine;\n\n[RequireComponent(typeof(Rigidbody2D))]\npublic sealed class PlayerMotor2D : MonoBehaviour\n{\n    [SerializeField] private float moveSpeed = 7.5f;\n    private Rigidbody2D _rb;\n    private float _inputX;\n\n    private void Awake() => _rb = GetComponent<Rigidbody2D>();\n\n    private void Update() => _inputX = Input.GetAxisRaw(\"Horizontal\");\n\n    private void FixedUpdate()\n    {\n        _rb.linearVelocity = new Vector2(_inputX * moveSpeed, _rb.linearVelocity.y);\n    }\n}"
                  },
                  {
                    "Title": "ScriptableObject Weapon Stat Definition",
                    "Language": "CSharp",
                    "Engine": "Unity",
                    "EngineVersion": "Unity 2022.3 LTS / Unity 6",
                    "FileName": "WeaponConfig.cs",
                    "SetupNotes": "Create shared tuning assets in Project via Right Click -> Create -> Grail -> Weapon Config.",
                    "Code": "using UnityEngine;\n\n[CreateAssetMenu(menuName = \"Grail/Weapon Config\")]\npublic sealed class WeaponConfig : ScriptableObject\n{\n    public float Damage = 25f;\n    public float CooldownSeconds = 0.25f;\n    public float ProjectileSpeed = 18f;\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"Unity Execution Order","Url":"https://docs.unity3d.com/Manual/ExecutionOrder.html","Source":"Unity Manual"},{"Title":"Unity ScriptableObjects","Url":"https://docs.unity3d.com/Manual/class-ScriptableObject.html","Source":"Unity Manual"}]""",
            RelatedMechanicsJson = """["2d-platformer-movement","jumping-and-double-jumping","finite-state-machine"]"""
        },
        new()
        {
            Slug = "godot",
            Category = CodexCategory.Engine,
            SubCategory = "Godot",
            Title = "Godot Engine 4 (4.3+)",
            Summary = "Lightweight, open-source node-tree engine with GDScript and C# (.NET) support.",
            EngineVersion = "Godot 4.3+",
            Difficulty = DifficultyLevel.Beginner,
            TagsCsv = "godot,gdscript,nodes,scenes,signals",
            OverviewMarkdown = """
                Godot organizes everything as a **Scene Tree** of **Nodes**. Every scene (`.tscn`) can be nested inside another scene, combining inheritance and composition cleanly.
                """,
            SyntaxMarkdown = """
                ### Key 2D & 3D Physics Nodes
                - `CharacterBody2D` / `CharacterBody3D`: Player and NPC kinematic controllers using `move_and_slide()`.
                - `RigidBody2D` / `RigidBody3D`: Full simulated physics bodies (crates, ragdolls).
                - `Area2D` / `Area3D`: Trigger zones, hitboxes, hurtboxes, and pickups.
                """,
            PatternsMarkdown = """
                - **Signals:** Connect child signals to parent handlers (`health.died.connect(_on_player_died)`).
                - **Delta in `move_and_slide()`:** In Godot 4, `CharacterBody2D.velocity` is already multiplied by `delta` internally inside `move_and_slide()`—do **not** multiply `velocity` by `delta`!
                """,
            EngineIntegrationMarkdown = """
                - Uses `res://` project-relative resource paths and `user://` for persistent save data.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "CharacterBody2D Movement & Typed Signal",
                    "Language": "GDScript",
                    "Engine": "Godot",
                    "EngineVersion": "Godot 4.3+",
                    "FileName": "player_body.gd",
                    "SetupNotes": "Attach to CharacterBody2D; move_and_slide() automatically multiplies velocity by delta.",
                    "Code": "extends CharacterBody2D\nsignal health_changed(current: int, maximum: int)\n\n@export var speed: float = 240.0\nvar gravity: float = ProjectSettings.get_setting(\"physics/2d/default_gravity\")\n\nfunc _physics_process(delta: float) -> void:\n\tvar axis := Input.get_axis(\"ui_left\", \"ui_right\")\n\tvelocity.x = axis * speed\n\tvelocity.y += gravity * delta\n\tmove_and_slide()"
                  },
                  {
                    "Title": "JSON Save File via user://",
                    "Language": "GDScript",
                    "Engine": "Godot",
                    "EngineVersion": "Godot 4.3+",
                    "FileName": "save_store.gd",
                    "SetupNotes": "Writes persistent player progress to Godot's cross-platform user:// directory.",
                    "Code": "class_name SaveStore\nconst SAVE_PATH := \"user://save_slot_1.json\"\n\nstatic func write_state(payload: Dictionary) -> void:\n\tvar file := FileAccess.open(SAVE_PATH, FileAccess.WRITE)\n\tif file:\n\t\tfile.store_string(JSON.stringify(payload, \"  \"))"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"Godot 4 Documentation","Url":"https://docs.godotengine.org/en/stable/","Source":"Godot Docs"},{"Title":"Nodes and Scenes","Url":"https://docs.godotengine.org/en/stable/getting_started/step_by_step/nodes_and_scenes.html","Source":"Godot Docs"}]""",
            RelatedMechanicsJson = """["2d-platformer-movement","2d-top-down-movement","enemy-patrol-and-chase"]"""
        },
        new()
        {
            Slug = "unreal",
            Category = CodexCategory.Engine,
            SubCategory = "Unreal",
            Title = "Unreal Engine 5 (5.4+)",
            Summary = "AAA 3D engine combining C++ systems programming with Blueprint visual scripting.",
            EngineVersion = "UE 5.4+",
            Difficulty = DifficultyLevel.Advanced,
            TagsCsv = "unreal,cpp,blueprints,uclass,enhancedinput",
            OverviewMarkdown = """
                Unreal Engine 5 uses an **Actor + Component** hierarchy (`AActor`, `UActorComponent`, `USceneComponent`) managed by `UWorld` and `AGameModeBase`. C++ defines core performance-critical systems while Designers extend them in **Blueprints**.
                """,
            SyntaxMarkdown = """
                ### Core Gameplay Framework Classes
                - `APawn` / `ACharacter`: Possessable entities (`ACharacter` includes `UCharacterMovementComponent`).
                - `APlayerController`: Handles input (`EnhancedInputComponent`), camera manager, and HUD.
                - `AGameModeBase`: Rules, spawning, and win/loss state.
                """,
            PatternsMarkdown = """
                - **C++ Base + Blueprint Child:** Put heavy math and interfaces in C++ (`UPROPERTY(EditDefaultsOnly)`), and assign meshes/VFX/tuning in a child Blueprint.
                """,
            EngineIntegrationMarkdown = """
                - Requires Visual Studio 2022 (Windows), Xcode (macOS), or Rider with C++ game development workloads to compile `.uproject` C++ modules.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Enhanced Input Binding in ACharacter",
                    "Language": "Cpp",
                    "Engine": "Unreal",
                    "EngineVersion": "UE 5.4+",
                    "FileName": "GrailCharacter.cpp",
                    "SetupNotes": "Assign MoveAction UInputAction in Blueprint child defaults under Enhanced Input.",
                    "Code": "void AGrailCharacter::SetupPlayerInputComponent(UInputComponent* PlayerInputComponent)\n{\n    Super::SetupPlayerInputComponent(PlayerInputComponent);\n    if (auto* Enhanced = Cast<UEnhancedInputComponent>(PlayerInputComponent))\n    {\n        Enhanced->BindAction(MoveAction, ETriggerEvent::Triggered, this, &AGrailCharacter::HandleMove);\n    }\n}\n\nvoid AGrailCharacter::HandleMove(const FInputActionValue& Value)\n{\n    const FVector2D Axis = Value.Get<FVector2D>();\n    AddMovementInput(GetActorForwardVector(), Axis.Y);\n    AddMovementInput(GetActorRightVector(), Axis.X);\n}"
                  },
                  {
                    "Title": "Blueprint-Readable Health Component",
                    "Language": "Cpp",
                    "Engine": "Unreal",
                    "EngineVersion": "UE 5.4+",
                    "FileName": "HealthComponent.h",
                    "SetupNotes": "Expose dynamic multicast delegates to Blueprint HUD widgets safely.",
                    "Code": "DECLARE_DYNAMIC_MULTICAST_DELEGATE_TwoParams(FOnHealthChanged, float, NewHealth, float, MaxHealth);\n\nUCLASS(ClassGroup=(Grail), meta=(BlueprintSpawnableComponent))\nclass UHealthComponent : public UActorComponent\n{\n    GENERATED_BODY()\npublic:\n    UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category=\"Stats\")\n    float MaxHealth = 100.f;\n\n    UPROPERTY(BlueprintAssignable)\n    FOnHealthChanged OnHealthChanged;\n};"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"Unreal Engine 5 Docs","Url":"https://dev.epicgames.com/documentation/en-us/unreal-engine/","Source":"Epic Games"},{"Title":"Gameplay Framework","Url":"https://dev.epicgames.com/documentation/en-us/unreal-engine/gameplay-framework-in-unreal-engine","Source":"Epic Games"}]""",
            RelatedMechanicsJson = """["3d-third-person-movement","3d-first-person-movement"]"""
        },
        new()
        {
            Slug = "monogame",
            Category = CodexCategory.Engine,
            SubCategory = "MonoGame",
            Title = "MonoGame Framework (3.8.2+)",
            Summary = "Code-first, open-source .NET C# framework (XNA successor) for 2D/3D custom engine builders.",
            EngineVersion = "MonoGame 3.8.2+ (.NET 10)",
            Difficulty = DifficultyLevel.Intermediate,
            TagsCsv = "monogame,csharp,dotnet,xna,spritebatch",
            OverviewMarkdown = """
                MonoGame gives you a clean, code-first game loop (`Initialize`, `LoadContent`, `Update`, `Draw`) without a heavy visual editor—ideal for developers who want full control over their ECS, rendering pipeline, and `.NET` architecture.
                """,
            SyntaxMarkdown = """
                ### Core Game Loop
                - `LoadContent()`: Load `Texture2D`, `SpriteFont`, `SoundEffect` via `ContentManager`.
                - `Update(GameTime)`: Advance simulation using `(float)gameTime.ElapsedGameTime.TotalSeconds`.
                - `Draw(GameTime)`: Batch sprites with `SpriteBatch.Begin()` / `Draw()` / `End()`.
                """,
            PatternsMarkdown = """
                - **Fixed-Timestep Physics:** Enable `IsFixedTimeStep = true` or implement a manual accumulator for deterministic platformer physics.
                """,
            EngineIntegrationMarkdown = """
                - Uses `MonoGame.Framework.DesktopGL` NuGet package for cross-platform Windows/Linux/macOS builds.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Crisp Pixel-Art SpriteBatch Draw Call",
                    "Language": "CSharp",
                    "Engine": "MonoGame",
                    "EngineVersion": "MonoGame 3.8.2+",
                    "FileName": "Game1.cs",
                    "SetupNotes": "Pass SamplerState.PointClamp and camera matrix directly to SpriteBatch.Begin().",
                    "Code": "protected override void Draw(GameTime gameTime)\n{\n    GraphicsDevice.Clear(new Color(10, 10, 14));\n    _spriteBatch.Begin(\n        sortMode: SpriteSortMode.Deferred,\n        blendState: BlendState.AlphaBlend,\n        samplerState: SamplerState.PointClamp,\n        transformMatrix: _camera.GetViewMatrix());\n    _player.Draw(_spriteBatch);\n    _spriteBatch.End();\n    base.Draw(gameTime);\n}"
                  },
                  {
                    "Title": "2D Camera Follow Transform Matrix",
                    "Language": "CSharp",
                    "Engine": "MonoGame",
                    "EngineVersion": "MonoGame 3.8.2+",
                    "FileName": "Camera2D.cs",
                    "SetupNotes": "Centers the tracked target on the viewport while supporting zoom.",
                    "Code": "public Matrix GetViewMatrix(Viewport viewport)\n{\n    return Matrix.CreateTranslation(-Position.X, -Position.Y, 0f) *\n           Matrix.CreateScale(Zoom, Zoom, 1f) *\n           Matrix.CreateTranslation(viewport.Width * 0.5f, viewport.Height * 0.5f, 0f);\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"MonoGame Documentation","Url":"https://docs.monogame.net","Source":"MonoGame"},{"Title":"MonoGame API Reference","Url":"https://docs.monogame.net/api/","Source":"MonoGame"}]""",
            RelatedMechanicsJson = """["2d-platformer-movement","finite-state-machine"]"""
        },

        // ================= GRAPHICS, MATH, ARCHITECTURE, PATTERNS, DEBUGGING =================
        new()
        {
            Slug = "rendering-pipeline",
            Category = CodexCategory.Graphics,
            SubCategory = "Rendering",
            Title = "2D & 3D Rendering Pipeline Essentials",
            Summary = "Draw calls, sprite batching, texture atlases, shaders, and frame-budget optimization.",
            Difficulty = DifficultyLevel.Intermediate,
            TagsCsv = "graphics,rendering,drawcalls,shaders,batching",
            OverviewMarkdown = """
                Every frame, the CPU prepares **draw calls** (mesh/quad + material + uniforms) and submits them to the GPU. Minimizing state changes via **texture atlases** and **sprite batching** is the #1 2D/3D rendering optimization.
                """,
            SyntaxMarkdown = """
                - **MVP Matrix:** `gl_Position = u_Projection * u_View * u_Model * vec4(a_Pos, 1.0);`
                - **Sprite Batching:** Group sprites sharing the same texture/material into one vertex buffer submission.
                """,
            PatternsMarkdown = """
                - **Pixel Art Crispness:** Use `Nearest` / `Point` filtering and snap camera coordinates or render to a fixed-resolution render target.
                """,
            EngineIntegrationMarkdown = """
                - **Unity:** Sprite Atlas + URP 2D. **Godot:** CanvasItem auto-batching + `texture_filter = Nearest`. **MonoGame:** `SpriteSortMode.Deferred` + `SamplerState.PointClamp`.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Sorted Texture-Atlas Sprite Batcher (C#)",
                    "Language": "CSharp",
                    "Engine": "MonoGame",
                    "EngineVersion": "MonoGame 3.8.2+",
                    "FileName": "AtlasRenderer.cs",
                    "SetupNotes": "Draws sprites sharing an atlas in one pass before flushing UI overlays.",
                    "Code": "public void RenderWorld(SpriteBatch sb, Texture2D atlas, ReadOnlySpan<SpriteItem> items)\n{\n    sb.Begin(SpriteSortMode.Texture, BlendState.AlphaBlend, SamplerState.PointClamp);\n    foreach (ref readonly var item in items)\n    {\n        sb.Draw(atlas, item.Position, item.SourceRect, Color.White, 0f, item.Origin, 1f, item.Effects, item.LayerDepth);\n    }\n    sb.End();\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"LearnOpenGL","Url":"https://learnopengl.com/","Source":"Joey de Vries"},{"Title":"RenderDoc","Url":"https://renderdoc.org/","Source":"RenderDoc"}]""",
            RelatedMechanicsJson = """[]"""
        },
        new()
        {
            Slug = "vectors-and-dot-product",
            Category = CodexCategory.Mathematics,
            SubCategory = "Linear Algebra",
            Title = "Vectors, Normalization & Dot/Cross Products",
            Summary = "Essential game math for movement, field-of-view cones, surface normals, and frame-independent damping.",
            Difficulty = DifficultyLevel.Beginner,
            TagsCsv = "math,vectors,dot-product,lerp,delta-time",
            OverviewMarkdown = """
                Game movement and AI rely on three operations: **Normalization** (unit direction), **Dot Product** (alignment / FOV check), and **Exponential Decay** (frame-rate independent smoothing).
                """,
            SyntaxMarkdown = """
                ```csharp
                // Field-of-view check using Dot Product
                Vector2 toTarget = Vector2.Normalize(targetPos - enemyPos);
                float alignment = Vector2.Dot(enemyForward, toTarget); // 1 = ahead, 0 = 90 deg, -1 = behind
                bool inVisionCone = alignment >= MathF.Cos(fovRadians * 0.5f);
                ```
                """,
            PatternsMarkdown = """
                - **Never use `Lerp(a, b, speed * dt)` without `1 - Exp(-k * dt)`** if exact frame-rate independence is required.
                """,
            EngineIntegrationMarkdown = """
                - Unity (`Vector2.Dot`), Godot (`vec.dot()`), Unreal (`FVector::DotProduct`), MonoGame (`Vector2.Dot`).
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "FOV Vision Cone & Frame-Rate Independent Damping",
                    "Language": "CSharp",
                    "Engine": "EngineAgnostic",
                    "EngineVersion": ".NET 10",
                    "FileName": "MathHelpers.cs",
                    "SetupNotes": "Works identically in Unity, Godot C#, and MonoGame via System.Numerics.",
                    "Code": "using System.Numerics;\n\npublic static class MathHelpers\n{\n    public static bool IsWithinVisionCone(Vector2 origin, Vector2 forward, Vector2 target, float halfAngleRad)\n    {\n        Vector2 delta = target - origin;\n        if (delta.LengthSquared() < 1e-6f) return true;\n        float dot = Vector2.Dot(Vector2.Normalize(forward), Vector2.Normalize(delta));\n        return dot >= MathF.Cos(halfAngleRad);\n    }\n\n    public static Vector2 Damp(Vector2 current, Vector2 target, float lambda, float dt)\n        => Vector2.Lerp(current, target, 1f - MathF.Exp(-lambda * dt));\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"Immersive Linear Algebra","Url":"https://immersivemath.com/ila/index.html","Source":"Immersive Math"},{"Title":"Red Blob Games","Url":"https://www.redblobgames.com/","Source":"Amit Patel"}]""",
            RelatedMechanicsJson = """["enemy-patrol-and-chase","2d-top-down-movement"]"""
        },
        new()
        {
            Slug = "fixed-timestep-and-game-loop",
            Category = CodexCategory.Architecture,
            SubCategory = "Core Loop",
            Title = "Fixed Timestep & Decoupled Game Architecture",
            Summary = "Separating deterministic simulation ticks from variable-rate rendering, plus event-driven decoupling.",
            Difficulty = DifficultyLevel.Intermediate,
            TagsCsv = "architecture,gameloop,timestep,events,decoupling",
            OverviewMarkdown = """
                Rendering runs at variable frame rates (60Hz, 144Hz, or dropped frames), while physics and collision must run at a **fixed timestep** (e.g., `1/60s`) to stay deterministic and prevent tunneling.
                """,
            SyntaxMarkdown = """
                ```csharp
                const float FixedDt = 1f / 60f;
                float accumulator = 0f;

                void Frame(float frameDt)
                {
                    accumulator += Math.Min(frameDt, 0.25f); // Spiral-of-death guard
                    while (accumulator >= FixedDt)
                    {
                        StepPhysics(FixedDt);
                        accumulator -= FixedDt;
                    }
                    Render(alpha: accumulator / FixedDt);
                }
                ```
                """,
            PatternsMarkdown = """
                - **Spiral of Death Clamp:** Always clamp `frameDt` (e.g., `0.25s`) before adding to the physics accumulator.
                """,
            EngineIntegrationMarkdown = """
                - Unity uses `FixedUpdate`; Godot uses `_physics_process`; Unreal uses Substepping; MonoGame uses `IsFixedTimeStep`.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Accumulator Fixed-Timestep Loop with Interpolation Alpha",
                    "Language": "CSharp",
                    "Engine": "EngineAgnostic",
                    "EngineVersion": ".NET 10",
                    "FileName": "SimulationLoop.cs",
                    "SetupNotes": "Pass alpha into renderer to interpolate between previous and current physics snapshots.",
                    "Code": "public sealed class SimulationLoop\n{\n    private const double FixedDt = 1.0 / 60.0;\n    private double _accumulator;\n\n    public void Advance(double frameDt, Action<double> stepFixed, Action<double> renderInterpolated)\n    {\n        _accumulator += Math.Min(frameDt, 0.25);\n        while (_accumulator >= FixedDt)\n        {\n            stepFixed(FixedDt);\n            _accumulator -= FixedDt;\n        }\n        renderInterpolated(_accumulator / FixedDt);\n    }\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"Fix Your Timestep","Url":"https://gafferongames.com/post/fix_your_timestep/","Source":"Gaffer On Games"}]""",
            RelatedMechanicsJson = """["2d-platformer-movement","finite-state-machine"]"""
        },
        new()
        {
            Slug = "observer-and-object-pool",
            Category = CodexCategory.DesignPattern,
            SubCategory = "Patterns",
            Title = "Observer, Object Pool & Command Patterns",
            Summary = "Core Gang-of-Four & game-specific patterns that eliminate GC spikes and spaghetti dependencies.",
            Difficulty = DifficultyLevel.Intermediate,
            TagsCsv = "patterns,observer,object-pool,command,architecture",
            OverviewMarkdown = """
                - **Observer (Events/Signals):** UI, audio, and achievements listen to gameplay events without `Player` knowing UI exists.
                - **Object Pool:** Pre-instantiates bullets/VFX and toggles active state instead of `Instantiate`/`Destroy` every shot.
                - **Command:** Encapsulates player actions as objects for input rebinding, undo, or replay systems.
                """,
            SyntaxMarkdown = """
                ```csharp
                public sealed class SimplePool<T> where T : class
                {
                    private readonly Queue<T> _available = new();
                    private readonly Func<T> _factory;
                    public SimplePool(Func<T> factory, int prewarm)
                    {
                        _factory = factory;
                        for (int i = 0; i < prewarm; i++) _available.Enqueue(_factory());
                    }
                    public T Rent() => _available.Count > 0 ? _available.Dequeue() : _factory();
                    public void Return(T item) => _available.Enqueue(item);
                }
                ```
                """,
            PatternsMarkdown = """
                - Always reset entity state (`velocity = Vector2.Zero`, `health = max`) when returning an item to a pool.
                """,
            EngineIntegrationMarkdown = """
                - Unity includes `UnityEngine.Pool.ObjectPool<T>` built-in.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Pre-Warmed Object Pool with Reset Callback",
                    "Language": "CSharp",
                    "Engine": "EngineAgnostic",
                    "EngineVersion": ".NET 10",
                    "FileName": "SimplePool.cs",
                    "SetupNotes": "Eliminates runtime Instantiate/GC allocations in bullet-hell or particle-heavy scenes.",
                    "Code": "public sealed class SimplePool<T> where T : class\n{\n    private readonly Stack<T> _free = new();\n    private readonly Func<T> _factory;\n    private readonly Action<T> _onReset;\n\n    public SimplePool(Func<T> factory, Action<T> onReset, int prewarm = 16)\n    {\n        _factory = factory;\n        _onReset = onReset;\n        for (int i = 0; i < prewarm; i++) _free.Push(factory());\n    }\n\n    public T Rent() => _free.Count > 0 ? _free.Pop() : _factory();\n    public void Return(T item) { _onReset(item); _free.Push(item); }\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"Game Programming Patterns","Url":"https://gameprogrammingpatterns.com/contents.html","Source":"Robert Nystrom"},{"Title":"Object Pool Pattern","Url":"https://gameprogrammingpatterns.com/object-pool.html","Source":"Robert Nystrom"}]""",
            RelatedMechanicsJson = """["projectile-system","finite-state-machine"]"""
        },
        new()
        {
            Slug = "physics-and-collision-debugging",
            Category = CodexCategory.Debugging,
            SubCategory = "Debugging",
            Title = "Physics Tunneling, Jitter & Input Debugging",
            Summary = "Systematic checklist for diagnosing clipped walls, camera jitter, and missed jump inputs.",
            Difficulty = DifficultyLevel.Intermediate,
            TagsCsv = "debugging,physics,jitter,tunneling,collision",
            OverviewMarkdown = """
                ### Top 4 Gameplay Bugs & Root Causes
                1. **Camera Jitter:** Moving the player in `FixedUpdate` / `_physics_process` while updating the camera in `Update` / `_process` without interpolation.
                2. **Projectile Tunneling:** Fast bullets skipping thin walls because discrete AABB checks only test end-of-frame positions—fix with **raycast/swept collision** (`Physics2D.Raycast` / `move_and_collide`).
                3. **Diagonal Speed Boost:** Forgetting `.normalized` / `.Normalized()` on 2D input vectors.
                4. **Unresponsive Jumps:** Missing **Coyote Time** (grace window after leaving a ledge) and **Jump Buffering** (remembering jump press before landing).
                """,
            SyntaxMarkdown = """
                - **Visual Gizmos:** Always draw velocity vectors, ground-check circles, and AI sight cones in debug builds (`Debug.DrawLine`, `queue_redraw()`, `DrawDebugLine`).
                """,
            PatternsMarkdown = """
                - Log state transitions (`[FSM] Idle -> Jump`) with frame timestamps when debugging animation/input races.
                """,
            EngineIntegrationMarkdown = """
                - Enable **Visible Collision Shapes** in Godot (`Debug -> Visible Collision Shapes`) or **Physics Debugger** in Unity.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Swept Raycast Projectile Anti-Tunneling Check",
                    "Language": "CSharp",
                    "Engine": "Unity",
                    "EngineVersion": "Unity 2022.3 LTS / Unity 6",
                    "FileName": "SweptProjectile.cs",
                    "SetupNotes": "Tests the continuous segment [pos, nextPos] before advancing transform each step.",
                    "Code": "void StepProjectile(float dt)\n{\n    Vector2 step = _velocity * dt;\n    RaycastHit2D hit = Physics2D.Raycast(_position, _velocity.normalized, step.magnitude, _hitMask);\n    if (hit.collider != null)\n    {\n        OnImpact(hit.point, hit.normal, hit.collider);\n        return;\n    }\n    _position += step;\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"Godot Debugging Overview","Url":"https://docs.godotengine.org/en/stable/tutorials/scripting/debug/overview_of_debugging_tools.html","Source":"Godot Docs"}]""",
            RelatedMechanicsJson = """["2d-platformer-movement","jumping-and-double-jumping"]"""
        },
        new()
        {
            Slug = "shader-authoring-and-pbr",
            Category = CodexCategory.Graphics,
            SubCategory = "Shaders & Lighting",
            Title = "Shader Authoring, UV Math & Physically Based Rendering",
            Summary = "Coordinate spaces, Fresnel rim lighting, normal mapping, and branchless GPU shader math.",
            Difficulty = DifficultyLevel.Intermediate,
            TagsCsv = "graphics,shaders,pbr,uv,lighting,fresnel",
            OverviewMarkdown = """
                Modern 2D/3D materials rely on standardized **PBR (Albedo, Metallic, Roughness, Normal)** channels and clean UV transforms so assets look cohesive under dynamic lights.
                """,
            SyntaxMarkdown = """
                - **Fresnel Term:** `float fresnel = pow(1.0 - clamp(dot(N, V), 0.0, 1.0), 5.0);` highlights silhouettes naturally.
                - **Linear vs sRGB:** Always sample color textures as `sRGB -> Linear` and keep normal/roughness maps linear.
                """,
            PatternsMarkdown = """
                - Pre-compute vertex normal transforms in the vertex stage rather than doing matrix multiplies per fragment.
                """,
            EngineIntegrationMarkdown = """
                - Works across Unity URP HLSL/ShaderGraph, Godot `.gdshader`, Unreal Material Graph, and MonoGame Effect shaders.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Silhouette Fresnel Rim Highlight",
                    "Language": "GLSL",
                    "Engine": "Godot",
                    "EngineVersion": "GLSL ES 3.0 / Godot 4",
                    "FileName": "rim_highlight.gdshader",
                    "SetupNotes": "Attach as a Spatial shader for interactable NPCs or loot highlights.",
                    "Code": "shader_type spatial;\nuniform vec4 rim_color : source_color = vec4(0.0, 0.6, 1.0, 1.0);\nuniform float rim_power : hint_range(1.0, 8.0) = 3.5;\n\nvoid fragment() {\n    float fresnel = pow(1.0 - clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0), rim_power);\n    EMISSION = rim_color.rgb * fresnel * 1.4;\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"LearnOpenGL","Url":"https://learnopengl.com/","Source":"Joey de Vries"},{"Title":"The Book of Shaders","Url":"https://thebookofshaders.com/","Source":"The Book of Shaders"}]""",
            RelatedMechanicsJson = """[]"""
        },
        new()
        {
            Slug = "framebuffers-and-post-processing",
            Category = CodexCategory.Graphics,
            SubCategory = "Post-Processing",
            Title = "Framebuffers, Bloom & Screen-Space Effects",
            Summary = "Render targets, HDR buffers, dual-Kawase bloom, and pixel-perfect integer upscaling.",
            Difficulty = DifficultyLevel.Advanced,
            TagsCsv = "graphics,framebuffer,render-target,post-processing,bloom",
            OverviewMarkdown = """
                Rendering the scene into an offscreen **framebuffer (FBO / RenderTarget2D)** unlocks crisp integer pixel-art scaling, shockwave distortion, and HDR bloom.
                """,
            SyntaxMarkdown = """
                - Render world at virtual resolution (e.g. `480x270`) into an offscreen target, then composite onto the backbuffer at integer scale with `Point` sampling.
                """,
            PatternsMarkdown = """
                - Pool transient render targets across passes (`mip0 -> mip1 -> mip2`) to save VRAM and memory bandwidth.
                """,
            EngineIntegrationMarkdown = """
                - Unity URP ScriptableRenderPass; Godot `SubViewport` / `CompositorEffect`; MonoGame `RenderTarget2D`.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Virtual Resolution Pixel-Perfect RenderTarget (MonoGame)",
                    "Language": "CSharp",
                    "Engine": "MonoGame",
                    "EngineVersion": "MonoGame 3.8.2+",
                    "FileName": "PixelTargetRenderer.cs",
                    "SetupNotes": "Renders crisp 320x180 world art and letterboxes cleanly onto any window size.",
                    "Code": "public void DrawScaled(SpriteBatch sb, GraphicsDevice gd, RenderTarget2D virtualTarget)\n{\n    int scale = Math.Max(1, Math.Min(gd.Viewport.Width / 320, gd.Viewport.Height / 180));\n    int w = 320 * scale, h = 180 * scale;\n    var dest = new Rectangle((gd.Viewport.Width - w) / 2, (gd.Viewport.Height - h) / 2, w, h);\n    gd.SetRenderTarget(null);\n    sb.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.PointClamp);\n    sb.Draw(virtualTarget, dest, Color.White);\n    sb.End();\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"LearnOpenGL","Url":"https://learnopengl.com/","Source":"Joey de Vries"},{"Title":"RenderDoc","Url":"https://renderdoc.org/","Source":"RenderDoc"}]""",
            RelatedMechanicsJson = """[]"""
        },
        new()
        {
            Slug = "matrices-and-transforms",
            Category = CodexCategory.Mathematics,
            SubCategory = "Linear Algebra",
            Title = "Matrices, Basis Vectors & Coordinate Transforms",
            Summary = "SRT multiplication order, local-to-world conversion, and extracting forward/right/up axes.",
            Difficulty = DifficultyLevel.Intermediate,
            TagsCsv = "math,matrices,transforms,spaces,basis",
            OverviewMarkdown = """
                Transform matrices compose Scale, Rotation, and Translation (`T * R * S` in column-major math or `S * R * T` in row-major frameworks) so child objects inherit parent transforms effortlessly.
                """,
            SyntaxMarkdown = """
                - **World to Screen:** `ScreenPos = Projection * View * Model * LocalPos`
                - Always check handedness (`Right-Handed Y-Up` in Godot/OpenGL vs `Left-Handed Y-Up` in Unity vs `Z-Up` in Unreal).
                """,
            PatternsMarkdown = """
                - Keep uniform scaling (`1,1,1`) on parent physics nodes to avoid skewing child collider normals.
                """,
            EngineIntegrationMarkdown = """
                - Godot `Transform2D` / `Transform3D`; Unity `Matrix4x4`; System.Numerics `Matrix4x4`.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Local-to-World Point & Orbit Basis Conversion",
                    "Language": "CSharp",
                    "Engine": "EngineAgnostic",
                    "EngineVersion": ".NET 10",
                    "FileName": "TransformBasis.cs",
                    "SetupNotes": "Transforms local muzzle offsets into world space regardless of character facing.",
                    "Code": "using System.Numerics;\n\npublic static Vector3 LocalToWorldPoint(Matrix4x4 worldMatrix, Vector3 localOffset)\n    => Vector3.Transform(localOffset, worldMatrix);"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"Immersive Linear Algebra","Url":"https://immersivemath.com/ila/index.html","Source":"Immersive Math"},{"Title":"System.Numerics API","Url":"https://learn.microsoft.com/en-us/dotnet/api/system.numerics","Source":"Microsoft Learn"}]""",
            RelatedMechanicsJson = """["3d-first-person-movement","3d-third-person-movement"]"""
        },
        new()
        {
            Slug = "quaternions-and-interpolation",
            Category = CodexCategory.Mathematics,
            SubCategory = "3D Orientation",
            Title = "Quaternions, Slerp & Smooth Curve Easing",
            Summary = "Eliminating gimbal lock with unit quaternions, spherical interpolation, and easing functions.",
            Difficulty = DifficultyLevel.Intermediate,
            TagsCsv = "math,quaternions,slerp,rotation,easing,gimbal-lock",
            OverviewMarkdown = """
                Euler angles suffer from **gimbal lock** when pitch approaches `±90°`. Representing 3D orientation with normalized **Quaternions** guarantees smooth shortest-path rotation via `Slerp` / `Nlerp`.
                """,
            SyntaxMarkdown = """
                - Always **re-normalize** quaternions after repeated multiplication or accumulation to avoid floating-point drift.
                """,
            PatternsMarkdown = """
                - Multiply `qParent * qLocal` carefully and avoid mixing degrees with radians.
                """,
            EngineIntegrationMarkdown = """
                - Unity `Quaternion.Slerp`; Godot `Basis.slerp` / `Quaternion`; Unreal `FQuat::Slerp`.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Frame-Rate Independent Smooth Turret Rotation",
                    "Language": "CSharp",
                    "Engine": "EngineAgnostic",
                    "EngineVersion": ".NET 10",
                    "FileName": "TurretAim.cs",
                    "SetupNotes": "Uses exponential decay with Quaternion.Slerp for smooth shortest-arc tracking.",
                    "Code": "using System.Numerics;\n\npublic static Quaternion SmoothLookAt(\n    Quaternion current,\n    Vector3 turretPos,\n    Vector3 targetPos,\n    float turnRate,\n    float dt)\n{\n    Vector3 dir = Vector3.Normalize(targetPos - turretPos);\n    float yaw = MathF.Atan2(dir.X, dir.Z);\n    Quaternion desired = Quaternion.CreateFromYawPitchRoll(yaw, 0f, 0f);\n    float t = 1f - MathF.Exp(-turnRate * dt);\n    return Quaternion.Normalize(Quaternion.Slerp(current, desired, t));\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"Easings Cheat Sheet","Url":"https://easings.net/","Source":"Easings.net"},{"Title":"Freya Holmér Math","Url":"https://acegikmo.com/","Source":"Acegikmo"}]""",
            RelatedMechanicsJson = """["3d-third-person-movement","enemy-patrol-and-chase"]"""
        },
        new()
        {
            Slug = "entity-component-system-architecture",
            Category = CodexCategory.Architecture,
            SubCategory = "ECS & Data Layout",
            Title = "Data-Oriented Design & Entity Component System (ECS)",
            Summary = "Struct-of-arrays cache locality, sparse sets vs archetypes, and when OOP composition beats ECS.",
            Difficulty = DifficultyLevel.Advanced,
            TagsCsv = "architecture,ecs,dod,cache,performance",
            OverviewMarkdown = """
                **ECS** separates pure data (`Component` structs) from stateless behavior (`System` loops), packing active components contiguously in CPU cache lines for 10,000+ simultaneous entities.
                """,
            SyntaxMarkdown = """
                - **Component:** `struct Velocity { public float X, Y; }` — zero behavior, zero virtual dispatch.
                - **System:** Tight `foreach` or SIMD pass updating matching entities linearly.
                """,
            PatternsMarkdown = """
                - Start with regular node/component composition until profiling proves iteration or allocation overhead warrants ECS (`Arch`, `Flecs`, `EnTT`).
                """,
            EngineIntegrationMarkdown = """
                - Use `Arch` in .NET/MonoGame/Godot C#, `EnTT` or `Flecs` in C++, and Unity DOTS (`Entities`) for mega-crowds.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Cache-Friendly Struct-of-Arrays Velocity Pass",
                    "Language": "CSharp",
                    "Engine": "EngineAgnostic",
                    "EngineVersion": ".NET 10",
                    "FileName": "SoAMovementSystem.cs",
                    "SetupNotes": "Zero heap allocations per tick; linear array scan maximizes L1 cache hits.",
                    "Code": "public static void StepPositions(Span<float> posX, Span<float> posY, ReadOnlySpan<float> velX, ReadOnlySpan<float> velY, float dt)\n{\n    for (int i = 0; i < posX.Length; i++)\n    {\n        posX[i] += velX[i] * dt;\n        posY[i] += velY[i] * dt;\n    }\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"ECS FAQ","Url":"https://github.com/SanderMertens/ecs-faq","Source":"Sander Mertens"},{"Title":"Data-Oriented Design Book","Url":"https://www.dataorienteddesign.com/dodbook/","Source":"Richard Fabian"}]""",
            RelatedMechanicsJson = """["projectile-system","enemy-patrol-and-chase"]"""
        },
        new()
        {
            Slug = "save-systems-and-serialization",
            Category = CodexCategory.Architecture,
            SubCategory = "Persistence",
            Title = "Save Systems, Versioning & Atomic Writes",
            Summary = "Schema migration, crash-safe temp-file swaps, and decoupling save DTOs from runtime objects.",
            Difficulty = DifficultyLevel.Intermediate,
            TagsCsv = "architecture,saving,serialization,json,migration",
            OverviewMarkdown = """
                A resilient save system never serializes live engine nodes directly—it maps explicit **Save DTOs** with a `Version` integer and writes atomically (`save.tmp` -> `save.json`) so a mid-write power loss never corrupts a slot.
                """,
            SyntaxMarkdown = """
                - Always stamp `"version": 2` at the root and run sequential upgraders (`v1 -> v2 -> v3`) on load.
                """,
            PatternsMarkdown = """
                - Store player saves in OS user data (`user://` in Godot, `Application.persistentDataPath` in Unity, `%LOCALAPPDATA%` on Windows)—never inside install folders.
                """,
            EngineIntegrationMarkdown = """
                - System.Text.Json (source-generated for AOT/trimming) or Godot `FileAccess`.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Crash-Safe Atomic Save File Swap (.NET)",
                    "Language": "CSharp",
                    "Engine": "EngineAgnostic",
                    "EngineVersion": ".NET 10",
                    "FileName": "AtomicSaveStore.cs",
                    "SetupNotes": "Writes and flushes to a temp file before replacing the live save slot.",
                    "Code": "using System.Text.Json;\n\npublic sealed record SaveSlotV1(int Version, int LevelIndex, float Health, float X, float Y);\n\npublic static void WriteSlot(string path, SaveSlotV1 slot)\n{\n    Directory.CreateDirectory(Path.GetDirectoryName(path)!);\n    string tmp = path + \".tmp\";\n    string json = JsonSerializer.Serialize(slot);\n    File.WriteAllText(tmp, json);\n    File.Move(tmp, path, overwrite: true);\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"Godot Saving Games Guide","Url":"https://docs.godotengine.org/en/stable/tutorials/io/saving_games.html","Source":"Godot Docs"}]""",
            RelatedMechanicsJson = """["health-and-damage"]"""
        },
        new()
        {
            Slug = "state-machine-and-command-pattern",
            Category = CodexCategory.DesignPattern,
            SubCategory = "Gameplay Behavior",
            Title = "Hierarchical State Machines & Input Commands",
            Summary = "Explicit state enter/exit contracts, undo/replay command queues, and avoiding boolean flag soup.",
            Difficulty = DifficultyLevel.Beginner,
            TagsCsv = "patterns,fsm,state-machine,command,input,replay",
            OverviewMarkdown = """
                Replace fragile booleans (`isJumping && !isDashing && !isHurt`) with explicit **State** objects (`Enter`, `Tick`, `Exit`) paired with timestamped **Commands** for crisp combat, AI, and deterministic replays.
                """,
            SyntaxMarkdown = """
                - Guarantee `Exit()` runs before the next state's `Enter()` so timers, hitboxes, and VFX always clean up.
                """,
            PatternsMarkdown = """
                - Use a flat 1-level enum or State object table first; reach for Hierarchical FSM (pushdown stack) only for pause/dialog/cutscene overlays.
                """,
            EngineIntegrationMarkdown = """
                - Pairs cleanly with Godot child State nodes and Unity C# plain state classes.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Interface-Based Player FSM Driver",
                    "Language": "CSharp",
                    "Engine": "EngineAgnostic",
                    "EngineVersion": ".NET 10",
                    "FileName": "StateMachine.cs",
                    "SetupNotes": "Guarantees deterministic Exit() cleanup on every transition.",
                    "Code": "public interface IActorState\n{\n    void Enter();\n    void Tick(float dt);\n    void Exit();\n}\n\npublic sealed class StateMachine\n{\n    public IActorState? Current { get; private set; }\n    public void TransitionTo(IActorState next)\n    {\n        Current?.Exit();\n        Current = next;\n        Current.Enter();\n    }\n    public void Update(float dt) => Current?.Tick(dt);\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"State Pattern","Url":"https://gameprogrammingpatterns.com/state.html","Source":"Robert Nystrom"},{"Title":"Command Pattern","Url":"https://gameprogrammingpatterns.com/command.html","Source":"Robert Nystrom"}]""",
            RelatedMechanicsJson = """["finite-state-machine","dash-and-sprint"]"""
        },
        new()
        {
            Slug = "service-locator-and-event-bus",
            Category = CodexCategory.DesignPattern,
            SubCategory = "Decoupling",
            Title = "Event Bus, Dependency Injection & Service Locator",
            Summary = "Clean cross-system communication between gameplay, audio, and HUD without brittle Singletons.",
            Difficulty = DifficultyLevel.Intermediate,
            TagsCsv = "patterns,event-bus,events,singleton,architecture",
            OverviewMarkdown = """
                Instead of global `GameManager.Instance.Hud.SetHp(hp)` chains, emit domain events on a typed **Event Bus** or inject interfaces cleanly at scene composition time.
                """,
            SyntaxMarkdown = """
                - Always **unsubscribe** in `OnDisable()` / `_exit_tree()` to eliminate dangling references and scene reload leaks.
                """,
            PatternsMarkdown = """
                - Keep event payloads small `readonly record struct` values so firing combat/UI events never allocates on the GC heap.
                """,
            EngineIntegrationMarkdown = """
                - Godot typed `signal` autoloads; Unity C# events / ScriptableObject channels; MonoGame DI containers.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Zero-Dependency Typed Gameplay Event Channel",
                    "Language": "CSharp",
                    "Engine": "EngineAgnostic",
                    "EngineVersion": ".NET 10",
                    "FileName": "EventChannel.cs",
                    "SetupNotes": "Pair Subscribe() with Unsubscribe() inside lifecycle teardown hooks.",
                    "Code": "public readonly record struct DamageEvent(int TargetId, int Amount, bool Critical);\n\npublic sealed class EventChannel<T>\n{\n    private Action<T>? _listeners;\n    public void Subscribe(Action<T> handler) => _listeners += handler;\n    public void Unsubscribe(Action<T> handler) => _listeners -= handler;\n    public void Publish(in T payload) => _listeners?.Invoke(payload);\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"Observer Pattern","Url":"https://gameprogrammingpatterns.com/observer.html","Source":"Robert Nystrom"},{"Title":"Component Pattern","Url":"https://gameprogrammingpatterns.com/component.html","Source":"Robert Nystrom"}]""",
            RelatedMechanicsJson = """["health-and-damage","finite-state-machine"]"""
        },
        new()
        {
            Slug = "frame-time-and-memory-profiling",
            Category = CodexCategory.Debugging,
            SubCategory = "Profiling & Telemetry",
            Title = "Frame-Time Budgeting, GC Spikes & GPU Profiling",
            Summary = "Hitting 16.6ms / 8.3ms frame budgets with Tracy, RenderDoc, Unity Profiler, and Unreal Insights.",
            Difficulty = DifficultyLevel.Intermediate,
            TagsCsv = "debugging,profiling,tracy,renderdoc,gc,performance",
            OverviewMarkdown = """
                At **60 FPS** your entire CPU + GPU frame budget is **16.67ms** (only **8.33ms** at 120 FPS). Never optimize blind—capture a trace first to prove whether you are **CPU-bound**, **GC-bound**, or **GPU fill-rate bound**.
                """,
            SyntaxMarkdown = """
                - **Unity:** Window -> Analysis -> Profiler + Memory Profiler.
                - **Godot:** Debugger -> Monitors / Visual Profiler.
                - **Unreal:** `stat unit`, `stat fps`, and Unreal Insights traces.
                """,
            PatternsMarkdown = """
                - Instrument hot paths with scoped profiler markers (`ProfilerMarker`, `TRACE_CPUPROFILER_EVENT_SCOPE`, Tracy zones) and inspect frame P99 spikes—not averages.
                """,
            EngineIntegrationMarkdown = """
                - Use RenderDoc frame captures whenever overdraw, shader complexity, or missing render-target state slows down drawing.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Lightweight Stopwatch Frame-Phase Meter",
                    "Language": "CSharp",
                    "Engine": "EngineAgnostic",
                    "EngineVersion": ".NET 10",
                    "FileName": "FrameMeter.cs",
                    "SetupNotes": "Measures exact sub-system microseconds with zero heap allocation.",
                    "Code": "using System.Diagnostics;\n\npublic static class FrameMeter\n{\n    public static double MeasureMs(Action work)\n    {\n        long start = Stopwatch.GetTimestamp();\n        work();\n        return Stopwatch.GetElapsedTime(start).TotalMilliseconds;\n    }\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"Tracy Profiler","Url":"https://github.com/wolfpld/tracy","Source":"Tracy"},{"Title":"Unity Profiler Manual","Url":"https://docs.unity3d.com/Manual/Profiler.html","Source":"Unity Manual"},{"Title":"Unreal Insights","Url":"https://dev.epicgames.com/documentation/en-us/unreal-engine/unreal-insights-in-unreal-engine","Source":"Epic Games"}]""",
            RelatedMechanicsJson = """["projectile-system"]"""
        },
        new()
        {
            Slug = "determinism-and-network-desync-debugging",
            Category = CodexCategory.Debugging,
            SubCategory = "Simulation & Netcode",
            Title = "Simulation Determinism, PRNG Seeding & Desync Debugging",
            Summary = "Isolating non-deterministic execution order, float drift, and replay/rollback divergence.",
            Difficulty = DifficultyLevel.Advanced,
            TagsCsv = "debugging,determinism,prng,netcode,desync,replay",
            OverviewMarkdown = """
                If two runs with identical inputs diverge, look immediately for: **unsorted dictionary iteration**, **unseeded/global RNG calls**, **mixing `Update` with physics ticks**, or **cross-platform transcendental math differences**.
                """,
            SyntaxMarkdown = """
                - Pass explicit integer `tick` numbers and explicit `Random(seed)` instances into simulation modules.
                - Log checksum hashes (`XXHash` over entity positions & RNG state) per tick during automated soak tests.
                """,
            PatternsMarkdown = """
                - Record failing player inputs as JSON/binary logs so QA bugs can be replayed deterministically offline.
                """,
            EngineIntegrationMarkdown = """
                - Applies to lockstep/rollback fighters, deterministic replays, and procedural level generators.
                """,
            CodeExamplesJson = """
                [
                  {
                    "Title": "Deterministic Tick State Checksum Logger",
                    "Language": "CSharp",
                    "Engine": "EngineAgnostic",
                    "EngineVersion": ".NET 10",
                    "FileName": "StateChecksum.cs",
                    "SetupNotes": "Compare per-tick hashes between recorded runs to pinpoint exact divergence frames.",
                    "Code": "public static uint ComputeTickHash(uint tick, ReadOnlySpan<(int id, float x, float y)> bodies)\n{\n    var hash = new HashCode();\n    hash.Add(tick);\n    foreach (var (id, x, y) in bodies)\n    {\n        hash.Add(id);\n        hash.Add(BitConverter.SingleToInt32Bits(x));\n        hash.Add(BitConverter.SingleToInt32Bits(y));\n    }\n    return unchecked((uint)hash.ToHashCode());\n}"
                  }
                ]
                """,
            RelatedReferencesJson = """[{"Title":"Floating Point Determinism","Url":"https://gafferongames.com/post/floating_point_determinism/","Source":"Gaffer On Games"}]""",
            RelatedMechanicsJson = """["finite-state-machine"]"""
        }
    ];
}
