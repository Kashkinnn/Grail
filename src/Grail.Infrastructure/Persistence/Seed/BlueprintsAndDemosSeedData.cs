using Grail.Core.Entities;
using Grail.Core.Enums;

namespace Grail.Infrastructure.Persistence.Seed;

public static class BlueprintsAndDemosSeedData
{
    public static IReadOnlyList<SceneBlueprint> GetBlueprints() =>
    [
        new()
        {
            Slug = "godot-platformer-player",
            Title = "2D Platformer Player (Godot 4)",
            Engine = EngineKind.Godot,
            EngineVersion = "Godot 4.3+",
            Archetype = "2D Platformer",
            Description = "Modular Godot 4 CharacterBody2D hierarchy with decoupled StateMachine child nodes, Sprite2D, CollisionShape2D, and smoothed Camera2D.",
            RelatedMechanicSlug = "2d-platformer-movement",
            RelatedCodeRefsJson = """[{"Label":"player_controller.gd","Url":"/build/mechanics/2d-platformer-movement"},{"Label":"state_machine.gd","Url":"/build/mechanics/finite-state-machine"}]""",
            HierarchyJson = """
                {
                  "Id": "root",
                  "Name": "Player",
                  "NodeType": "CharacterBody2D",
                  "Description": "Root kinematic 2D physics body driving horizontal movement, gravity, coyote time, and move_and_slide().",
                  "ScriptRef": "res://scripts/player_controller.gd",
                  "Components": [
                    { "Name": "CharacterBody2D", "Purpose": "Built-in floor/wall/slope detection.", "KeyProperties": { "Motion Mode": "Grounded", "Floor Max Angle": "45 deg" } }
                  ],
                  "Configuration": { "Collision Layer": "1 (Player)", "Collision Mask": "2 (World), 4 (Hazards)" },
                  "Children": [
                    {
                      "Id": "sprite",
                      "Name": "Sprite2D",
                      "NodeType": "Sprite2D",
                      "Description": "Visual character sprite; flipped horizontally based on facing direction.",
                      "ScriptRef": null,
                      "Components": [{ "Name": "Sprite2D", "Purpose": "Renders character texture/sheet.", "KeyProperties": { "Texture Filter": "Nearest" } }],
                      "Configuration": { "Centered": "true" },
                      "Children": []
                    },
                    {
                      "Id": "col",
                      "Name": "CollisionShape2D",
                      "NodeType": "CollisionShape2D",
                      "Description": "Capsule or Rectangle collider sized slightly narrower than sprite art for forgiving edge feel.",
                      "ScriptRef": null,
                      "Components": [{ "Name": "CapsuleShape2D", "Purpose": "Smoothly slides over tile seams.", "KeyProperties": { "Radius": "12 px", "Height": "44 px" } }],
                      "Configuration": { "One Way Collision": "false" },
                      "Children": []
                    },
                    {
                      "Id": "fsm",
                      "Name": "StateMachine",
                      "NodeType": "Node",
                      "Description": "Coordinates mutually exclusive player states and routes physics/input callbacks.",
                      "ScriptRef": "res://scripts/state_machine.gd",
                      "Components": [{ "Name": "StateMachine", "Purpose": "Calls exit() on old state and enter() on new state.", "KeyProperties": { "Initial State": "Idle" } }],
                      "Configuration": {},
                      "Children": [
                        { "Id": "st-idle", "Name": "Idle", "NodeType": "State", "Description": "Zero horizontal input while grounded.", "ScriptRef": "res://scripts/states/idle.gd", "Components": [], "Configuration": {}, "Children": [] },
                        { "Id": "st-run", "Name": "Run", "NodeType": "State", "Description": "Grounded horizontal locomotion.", "ScriptRef": "res://scripts/states/run.gd", "Components": [], "Configuration": {}, "Children": [] },
                        { "Id": "st-jump", "Name": "Jump", "NodeType": "State", "Description": "Upward airborne impulse and variable jump cut.", "ScriptRef": "res://scripts/states/jump.gd", "Components": [], "Configuration": {}, "Children": [] },
                        { "Id": "st-fall", "Name": "Fall", "NodeType": "State", "Description": "Downward gravity with coyote-time & landing buffer.", "ScriptRef": "res://scripts/states/fall.gd", "Components": [], "Configuration": {}, "Children": [] },
                        { "Id": "st-attack", "Name": "Attack", "NodeType": "State", "Description": "Melee slash window activating Hitbox Area2D.", "ScriptRef": "res://scripts/states/attack.gd", "Components": [], "Configuration": {}, "Children": [] }
                      ]
                    },
                    {
                      "Id": "cam",
                      "Name": "Camera2D",
                      "NodeType": "Camera2D",
                      "Description": "Follows player with position smoothing and level boundary limits.",
                      "ScriptRef": null,
                      "Components": [{ "Name": "Camera2D", "Purpose": "Viewport camera.", "KeyProperties": { "Position Smoothing": "Enabled (8.0)", "Drag Horizontal": "Enabled" } }],
                      "Configuration": { "Limit Bottom": "1080" },
                      "Children": []
                    }
                  ]
                }
                """
        },
        new()
        {
            Slug = "unity-top-down-player",
            Title = "2D Top-Down Player (Unity)",
            Engine = EngineKind.Unity,
            EngineVersion = "Unity 2022.3 LTS / Unity 6",
            Archetype = "2D Top-Down",
            Description = "Unity GameObject composition for a top-down action character with zero-gravity Rigidbody2D, HealthComponent, and AimPivot.",
            RelatedMechanicSlug = "2d-top-down-movement",
            RelatedCodeRefsJson = """[{"Label":"TopDownController2D.cs","Url":"/build/mechanics/2d-top-down-movement"},{"Label":"HealthComponent.cs","Url":"/build/mechanics/health-and-damage"}]""",
            HierarchyJson = """
                {
                  "Id": "u-root",
                  "Name": "Player",
                  "NodeType": "GameObject",
                  "Description": "Root player GameObject holding physics, health, and top-down movement controller.",
                  "ScriptRef": "Assets/Scripts/TopDownController2D.cs",
                  "Components": [
                    { "Name": "Rigidbody2D", "Purpose": "Top-down 2D physics body.", "KeyProperties": { "Gravity Scale": "0", "Constraints": "Freeze Rotation Z" } },
                    { "Name": "CircleCollider2D", "Purpose": "Smooth sliding around tile corners.", "KeyProperties": { "Radius": "0.45" } },
                    { "Name": "HealthComponent", "Purpose": "Tracks HP and i-frames.", "KeyProperties": { "Max Health": "100", "iFrame Duration": "0.4s" } }
                  ],
                  "Configuration": { "Tag": "Player", "Layer": "Player" },
                  "Children": [
                    { "Id": "u-vis", "Name": "Visuals", "NodeType": "GameObject", "Description": "SpriteRenderer + Animator separated from physics root.", "ScriptRef": null, "Components": [{ "Name": "SpriteRenderer", "Purpose": "Renders character sprite.", "KeyProperties": { "Sorting Layer": "Actors" } }], "Configuration": {}, "Children": [] },
                    { "Id": "u-aim", "Name": "AimPivot", "NodeType": "Transform", "Description": "Rotates toward mouse cursor to orient weapon muzzle.", "ScriptRef": null, "Components": [], "Configuration": {}, "Children": [
                      { "Id": "u-muz", "Name": "MuzzlePoint", "NodeType": "Transform", "Description": "Spawn transform for pooled projectiles.", "ScriptRef": null, "Components": [], "Configuration": {}, "Children": [] }
                    ] }
                  ]
                }
                """
        },
        new()
        {
            Slug = "unreal-third-person-character",
            Title = "3D Third-Person Character (Unreal 5)",
            Engine = EngineKind.Unreal,
            EngineVersion = "UE 5.4+",
            Archetype = "3D Third-Person",
            Description = "Unreal Engine ACharacter actor hierarchy with USpringArmComponent camera boom and UCharacterMovementComponent.",
            RelatedMechanicSlug = "3d-third-person-movement",
            RelatedCodeRefsJson = """[{"Label":"GrailCharacter.cpp","Url":"/build/mechanics/3d-third-person-movement"}]""",
            HierarchyJson = """
                {
                  "Id": "ue-root",
                  "Name": "BP_GrailCharacter",
                  "NodeType": "ACharacter",
                  "Description": "C++ AGrailCharacter base extended by Blueprint for mesh and tuning.",
                  "ScriptRef": "Source/MyGame/GrailCharacter.cpp",
                  "Components": [
                    { "Name": "CapsuleComponent", "Purpose": "Root collision capsule.", "KeyProperties": { "Capsule Half Height": "88", "Radius": "34" } },
                    { "Name": "CharacterMovementComponent", "Purpose": "Replicated 3D locomotion.", "KeyProperties": { "bOrientRotationToMovement": "true", "MaxWalkSpeed": "600" } }
                  ],
                  "Configuration": { "Auto Possess Player": "Player 0" },
                  "Children": [
                    { "Id": "ue-mesh", "Name": "Mesh", "NodeType": "USkeletalMeshComponent", "Description": "Animated 3D character skeletal mesh.", "ScriptRef": null, "Components": [], "Configuration": {}, "Children": [] },
                    { "Id": "ue-boom", "Name": "CameraBoom", "NodeType": "USpringArmComponent", "Description": "Maintains orbit distance and performs camera collision probe.", "ScriptRef": null, "Components": [{ "Name": "SpringArmComponent", "Purpose": "Prevents camera clipping through walls.", "KeyProperties": { "Target Arm Length": "350", "bUsePawnControlRotation": "true" } }], "Configuration": {}, "Children": [
                      { "Id": "ue-cam", "Name": "FollowCamera", "NodeType": "UCameraComponent", "Description": "Active player viewport camera.", "ScriptRef": null, "Components": [], "Configuration": {}, "Children": [] }
                    ] }
                  ]
                }
                """
        },
        new()
        {
            Slug = "godot-enemy-ai",
            Title = "Patrol & Chase Enemy (Godot 4)",
            Engine = EngineKind.Godot,
            EngineVersion = "Godot 4.3+",
            Archetype = "AI / Combat",
            Description = "Godot 4 enemy scene combining CharacterBody2D navigation, DetectionZone Area2D, and Hurtbox.",
            RelatedMechanicSlug = "enemy-patrol-and-chase",
            RelatedCodeRefsJson = """[{"Label":"enemy_patrol_chase.gd","Url":"/build/mechanics/enemy-patrol-and-chase"}]""",
            HierarchyJson = """
                {
                  "Id": "ai-root",
                  "Name": "Enemy",
                  "NodeType": "CharacterBody2D",
                  "Description": "AI body switching between Patrol waypoints and Chase target.",
                  "ScriptRef": "res://scripts/enemy_patrol_chase.gd",
                  "Components": [{ "Name": "CharacterBody2D", "Purpose": "Moves enemy with obstacle sliding.", "KeyProperties": { "Speed": "130 px/s" } }],
                  "Configuration": { "Collision Layer": "4 (Enemies)" },
                  "Children": [
                    { "Id": "ai-sprite", "Name": "Sprite2D", "NodeType": "Sprite2D", "Description": "Enemy visual sprite.", "ScriptRef": null, "Components": [], "Configuration": {}, "Children": [] },
                    { "Id": "ai-col", "Name": "CollisionShape2D", "NodeType": "CollisionShape2D", "Description": "Body collider.", "ScriptRef": null, "Components": [], "Configuration": {}, "Children": [] },
                    { "Id": "ai-zone", "Name": "DetectionZone", "NodeType": "Area2D", "Description": "Circular aggro trigger detecting Player layer.", "ScriptRef": null, "Components": [{ "Name": "CircleShape2D", "Purpose": "Aggro radius.", "KeyProperties": { "Radius": "180 px" } }], "Configuration": { "Monitoring": "true", "Collision Mask": "1 (Player)" }, "Children": [] }
                  ]
                }
                """
        },
        new()
        {
            Slug = "unity-platformer-player",
            Title = "2D Platformer Character (Unity)",
            Engine = EngineKind.Unity,
            EngineVersion = "Unity 2022.3 LTS / Unity 6",
            Archetype = "2D Platformer",
            Description = "Unity 2D platformer Prefab hierarchy separating physics Rigidbody2D, GroundCheck sensor, AttackHitbox, and Animator visual child.",
            RelatedMechanicSlug = "jumping-and-double-jumping",
            RelatedCodeRefsJson = """[{"Label":"PlayerController2D.cs","Url":"/build/mechanics/2d-platformer-movement"},{"Label":"JumpController2D.cs","Url":"/build/mechanics/jumping-and-double-jumping"}]""",
            HierarchyJson = """
                {
                  "Id": "up-root",
                  "Name": "PlayerPlatformer",
                  "NodeType": "GameObject",
                  "Description": "Kinematic/dynamic physics root driving horizontal velocity and fixed-step jump timing.",
                  "ScriptRef": "Assets/Scripts/PlayerController2D.cs",
                  "Components": [
                    { "Name": "Rigidbody2D", "Purpose": "2D physics integration with frozen Z rotation.", "KeyProperties": { "Collision Detection": "Continuous", "Gravity Scale": "3.0" } },
                    { "Name": "CapsuleCollider2D", "Purpose": "Rounded feet prevent catching on tilemap seams.", "KeyProperties": { "Size": "0.75 x 1.5" } }
                  ],
                  "Configuration": { "Layer": "Player", "Tag": "Player" },
                  "Children": [
                    { "Id": "up-vis", "Name": "VisualRoot", "NodeType": "GameObject", "Description": "SpriteRenderer + Animator scaled independently for squash-and-stretch.", "ScriptRef": null, "Components": [{ "Name": "Animator", "Purpose": "Drives Idle/Run/Jump/Fall blend clips.", "KeyProperties": { "Update Mode": "Normal" } }], "Configuration": {}, "Children": [] },
                    { "Id": "up-gchk", "Name": "GroundCheck", "NodeType": "Transform", "Description": "OverlapCircle / BoxCast origin positioned at character feet.", "ScriptRef": null, "Components": [], "Configuration": { "Local Y": "-0.78" }, "Children": [] },
                    { "Id": "up-hb", "Name": "AttackHitbox", "NodeType": "Collider2D", "Description": "Trigger collider enabled only during active attack animation frames.", "ScriptRef": null, "Components": [{ "Name": "BoxCollider2D", "Purpose": "Damage volume.", "KeyProperties": { "Is Trigger": "true" } }], "Configuration": { "Layer": "PlayerAttack" }, "Children": [] }
                  ]
                }
                """
        },
        new()
        {
            Slug = "godot-hud-canvaslayer",
            Title = "Signal-Driven Game HUD (Godot 4)",
            Engine = EngineKind.Godot,
            EngineVersion = "Godot 4.3+",
            Archetype = "UI / HUD",
            Description = "Resolution-independent CanvasLayer HUD bound to Player signals without polling gameplay nodes every frame.",
            RelatedMechanicSlug = "health-and-damage",
            RelatedCodeRefsJson = """[{"Label":"health_component.gd","Url":"/build/mechanics/health-and-damage"}]""",
            HierarchyJson = """
                {
                  "Id": "hud-root",
                  "Name": "GameHUD",
                  "NodeType": "CanvasLayer",
                  "Description": "Screen-space UI overlay fixed at layer 10 independent of world Camera2D transform.",
                  "ScriptRef": "res://scripts/ui/game_hud.gd",
                  "Components": [{ "Name": "CanvasLayer", "Purpose": "Isolates UI transform from camera zoom and shake.", "KeyProperties": { "Layer": "10", "Follow Viewport": "false" } }],
                  "Configuration": { "Process Mode": "Always" },
                  "Children": [
                    { "Id": "hud-margin", "Name": "SafeMargin", "NodeType": "MarginContainer", "Description": "Safe-area padding around all viewport edges.", "ScriptRef": null, "Components": [{ "Name": "MarginContainer", "Purpose": "Maintains 24px margin at any aspect ratio.", "KeyProperties": { "Anchors": "Full Rect" } }], "Configuration": {}, "Children": [
                      { "Id": "hud-top", "Name": "TopBar", "NodeType": "HBoxContainer", "Description": "Distributes health bar and score counters horizontally.", "ScriptRef": null, "Components": [], "Configuration": {}, "Children": [
                        { "Id": "hud-hp", "Name": "HealthBar", "NodeType": "ProgressBar", "Description": "Updates via Signal health_changed(current, max).", "ScriptRef": null, "Components": [], "Configuration": { "Show Percentage": "false" }, "Children": [] },
                        { "Id": "hud-score", "Name": "ScoreLabel", "NodeType": "Label", "Description": "Formatted tabular numerals score counter.", "ScriptRef": null, "Components": [], "Configuration": {}, "Children": [] }
                      ] }
                    ] }
                  ]
                }
                """
        },
        new()
        {
            Slug = "monogame-tilemap-world",
            Title = "Code-First Tilemap & Entity Loop (MonoGame)",
            Engine = EngineKind.MonoGame,
            EngineVersion = "MonoGame 3.8.2+ (.NET 10)",
            Archetype = "2D Engine Loop",
            Description = "Deterministic MonoGame code architecture separating fixed-step WorldSimulation, ObjectPool, Camera2D matrix, and SpriteBatch layers.",
            RelatedMechanicSlug = "dash-and-sprint",
            RelatedCodeRefsJson = """[{"Label":"Game1.cs","Url":"/learn/engines/monogame"}]""",
            HierarchyJson = """
                {
                  "Id": "mg-root",
                  "Name": "GrailGame",
                  "NodeType": "Game",
                  "Description": "Root MonoGame host coordinating fixed timestep accumulation and layered SpriteBatch passes.",
                  "ScriptRef": "Program / Game1.cs",
                  "Components": [{ "Name": "GraphicsDeviceManager", "Purpose": "Configures backbuffer resolution, VSync, and HiDef profile.", "KeyProperties": { "IsFixedTimeStep": "true", "TargetElapsedTime": "16.67ms" } }],
                  "Configuration": { "SamplerState": "PointClamp" },
                  "Children": [
                    { "Id": "mg-world", "Name": "WorldSimulation", "NodeType": "CSharpService", "Description": "Owns tile collision grid, player controller, and pooled projectiles.", "ScriptRef": "Simulation/WorldSimulation.cs", "Components": [], "Configuration": { "Grid Tile": "16x16 px" }, "Children": [] },
                    { "Id": "mg-cam", "Name": "Camera2D", "NodeType": "CSharpComponent", "Description": "Builds Matrix.CreateTranslation * CreateScale view transform for SpriteBatch.Begin().", "ScriptRef": "Rendering/Camera2D.cs", "Components": [], "Configuration": { "Snap Subpixels": "true" }, "Children": [] },
                    { "Id": "mg-ui", "Name": "OverlayRenderer", "NodeType": "SpriteBatchPass", "Description": "Second SpriteBatch pass with Identity matrix for crisp screen-space HUD.", "ScriptRef": "Rendering/OverlayRenderer.cs", "Components": [], "Configuration": { "SortMode": "Deferred" }, "Children": [] }
                  ]
                }
                """
        },
        new()
        {
            Slug = "unreal-projectile-actor",
            Title = "Swept Projectile Actor (Unreal 5)",
            Engine = EngineKind.Unreal,
            EngineVersion = "UE 5.4+",
            Archetype = "3D Combat",
            Description = "High-velocity Unreal Engine 5 AActor combining USphereComponent swept blocking collision and UProjectileMovementComponent.",
            RelatedMechanicSlug = "projectile-system",
            RelatedCodeRefsJson = """[{"Label":"GrailProjectile.cpp","Url":"/build/mechanics/projectile-system"}]""",
            HierarchyJson = """
                {
                  "Id": "uep-root",
                  "Name": "AGrailProjectile",
                  "NodeType": "AActor",
                  "Description": "Pooled/spawned projectile actor driven by sub-stepped sweeping collision.",
                  "ScriptRef": "Source/MyGame/Combat/GrailProjectile.cpp",
                  "Components": [
                    { "Name": "SphereComponent", "Purpose": "Root collision volume generating OnComponentHit sweeps.", "KeyProperties": { "Collision Profile": "Projectile", "bReturnMaterialOnMove": "true" } },
                    { "Name": "ProjectileMovementComponent", "Purpose": "Integrates linear velocity, gravity scale, and optional homing.", "KeyProperties": { "InitialSpeed": "2400", "bSweepCollision": "true" } }
                  ],
                  "Configuration": { "InitialLifeSpan": "4.0s" },
                  "Children": [
                    { "Id": "uep-mesh", "Name": "StaticMesh", "NodeType": "UStaticMeshComponent", "Description": "No-collision visual projectile mesh.", "ScriptRef": null, "Components": [], "Configuration": { "Collision Enabled": "NoCollision" }, "Children": [] },
                    { "Id": "uep-vfx", "Name": "TrailFX", "NodeType": "UNiagaraComponent", "Description": "Ribbon emitter attached to projectile flight path.", "ScriptRef": null, "Components": [], "Configuration": { "Auto Activate": "true" }, "Children": [] }
                  ]
                }
                """
        }
    ];

    public static IReadOnlyList<Demonstration> GetDemonstrations() =>
    [
        new()
        {
            Slug = "platformer-controller",
            Title = "Playable 2D Platformer Controller",
            Category = "Movement",
            Difficulty = DifficultyLevel.Beginner,
            Summary = "Interactive 60fps platformer sandbox with platforms, coyote time, jump buffering, variable jump height, live state readout, and parameter sliders.",
            ControlsJson = """[{"Keys":"A / D or ← / →","Action":"Move Left / Right"},{"Keys":"Space / W / ↑","Action":"Jump (Hold for higher jump)"},{"Keys":"R","Action":"Reset Player"}]""",
            ParametersJson = """[{"Key":"moveSpeed","Label":"Move Speed","Min":120,"Max":460,"Step":10,"DefaultValue":260,"Unit":"px/s"},{"Key":"jumpForce","Label":"Jump Force","Min":260,"Max":620,"Step":10,"DefaultValue":440,"Unit":"px/s"},{"Key":"gravity","Label":"Gravity","Min":500,"Max":1800,"Step":50,"DefaultValue":1100,"Unit":"px/s²"},{"Key":"coyoteTime","Label":"Coyote Time","Min":0,"Max":0.30,"Step":0.02,"DefaultValue":0.12,"Unit":"s"}]""",
            EngineCaveat = "Browser HTML5 Canvas simulation at 60Hz fixed step. Real engines (Godot CharacterBody2D / Unity Rigidbody2D) add sub-stepped swept collision and slope normals.",
            RelatedMechanicSlug = "2d-platformer-movement",
            SortOrder = 1
        },
        new()
        {
            Slug = "top-down-movement",
            Title = "Top-Down Normalized Movement & Dash",
            Category = "Movement",
            Difficulty = DifficultyLevel.Beginner,
            Summary = "Compare normalized vs. unnormalized diagonal movement with smooth acceleration, friction, and cooldown-gated dash.",
            ControlsJson = """[{"Keys":"W A S D / Arrows","Action":"8-Way Movement"},{"Keys":"Space / Shift","Action":"Dash"},{"Keys":"R","Action":"Reset"}]""",
            ParametersJson = """[{"Key":"maxSpeed","Label":"Max Speed","Min":100,"Max":420,"Step":10,"DefaultValue":240,"Unit":"px/s"},{"Key":"accel","Label":"Acceleration","Min":400,"Max":3000,"Step":100,"DefaultValue":1600,"Unit":"px/s²"},{"Key":"normalize","Label":"Normalize Diagonal (1=On, 0=Off)","Min":0,"Max":1,"Step":1,"DefaultValue":1,"Unit":""}]""",
            EngineCaveat = "Browser Canvas simulation demonstrating vector normalization and exponential friction.",
            RelatedMechanicSlug = "2d-top-down-movement",
            SortOrder = 2
        },
        new()
        {
            Slug = "finite-state-machine",
            Title = "Finite State Machine Visualizer",
            Category = "Architecture",
            Difficulty = DifficultyLevel.Intermediate,
            Summary = "Live interactive FSM state graph (Idle, Run, Jump, Fall, Attack) showing real-time transitions, entry/exit logs, and timer states.",
            ControlsJson = """[{"Keys":"A / D","Action":"Run"},{"Keys":"Space","Action":"Jump"},{"Keys":"J / Click","Action":"Attack"}]""",
            ParametersJson = """[{"Key":"attackDuration","Label":"Attack Duration","Min":0.15,"Max":0.80,"Step":0.05,"DefaultValue":0.30,"Unit":"s"}]""",
            EngineCaveat = "Browser simulation illustrating state transition graphs; mirrors Godot Node FSM and C# IState patterns.",
            RelatedMechanicSlug = "finite-state-machine",
            SortOrder = 3
        },
        new()
        {
            Slug = "collision-detection",
            Title = "AABB & Circle Collision + Swept Raycast",
            Category = "Physics",
            Difficulty = DifficultyLevel.Intermediate,
            Summary = "Interactive collision lab showing AABB overlap, minimum translation vector (MTV) separation, and why fast projectiles need swept raycasts.",
            ControlsJson = """[{"Keys":"Mouse / Touch Drag","Action":"Move Probe Box"},{"Keys":"Click Fire","Action":"Launch Fast Projectile"}]""",
            ParametersJson = """[{"Key":"bulletSpeed","Label":"Projectile Speed","Min":200,"Max":2400,"Step":100,"DefaultValue":1200,"Unit":"px/s"},{"Key":"swept","Label":"Swept Raycast (1=On, 0=Discrete)","Min":0,"Max":1,"Step":1,"DefaultValue":1,"Unit":""}]""",
            EngineCaveat = "Browser 2D AABB/raycast simulation; production engines use spatial hashes or BVH broadphase trees.",
            RelatedMechanicSlug = "projectile-system",
            SortOrder = 4
        },
        new()
        {
            Slug = "camera-follow",
            Title = "Smooth Camera Follow, Deadzone & Trauma Shake",
            Category = "Juice",
            Difficulty = DifficultyLevel.Intermediate,
            Summary = "Test exponential camera damping, look-ahead, deadzone bounds, and trauma-squared screen shake (automatically clamped when prefers-reduced-motion is enabled).",
            ControlsJson = """[{"Keys":"W A S D / Arrows","Action":"Move Target"},{"Keys":"Space","Action":"Trigger Trauma Shake"}]""",
            ParametersJson = """[{"Key":"damping","Label":"Follow Damping","Min":1,"Max":20,"Step":1,"DefaultValue":8,"Unit":""},{"Key":"deadzone","Label":"Deadzone Radius","Min":0,"Max":90,"Step":5,"DefaultValue":35,"Unit":"px"},{"Key":"lookAhead","Label":"Look-Ahead","Min":0,"Max":100,"Step":5,"DefaultValue":40,"Unit":"px"}]""",
            EngineCaveat = "Browser Canvas simulation; respects OS prefers-reduced-motion accessibility setting.",
            RelatedMechanicSlug = "enemy-patrol-and-chase",
            SortOrder = 5
        }
    ];

    public static IReadOnlyList<CodeSnippet> GetSnippets() =>
    [
        new()
        {
            Slug = "exp-decay-smoothing",
            Title = "Frame-Rate Independent Exponential Decay",
            Category = "Math",
            Engine = EngineKind.EngineAgnostic,
            Language = LanguageKind.CSharp,
            EngineVersion = ".NET 10 / Unity / Godot / MonoGame",
            FileName = "MathUtils.cs",
            SetupNotes = "Drop into any static math helper class. Safe across variable frame rates.",
            Description = "Replaces naive Lerp(a, b, speed * dt) with mathematically frame-rate independent exponential smoothing.",
            TagsCsv = "math,lerp,smoothing,camera,deltatime",
            CodeRaw = """
                public static float ExpDecay(float current, float target, float decay, float deltaTime)
                {
                    return target + (current - target) * MathF.Exp(-decay * deltaTime);
                }
                """
        },
        new()
        {
            Slug = "godot-coyote-jump-timer",
            Title = "Godot 4 Coyote & Jump Buffer Helper",
            Category = "Movement",
            Engine = EngineKind.Godot,
            Language = LanguageKind.GDScript,
            EngineVersion = "Godot 4.3+",
            FileName = "jump_helper.gd",
            SetupNotes = "Call tick(delta, is_on_floor(), Input.is_action_just_pressed(\"jump\")) in _physics_process.",
            Description = "Reusable jump-feel timer class for Godot 4 CharacterBody2D platformers.",
            TagsCsv = "godot,gdscript,jump,coyote,buffer",
            CodeRaw = """
                class_name JumpFeelHelper
                extends RefCounted

                var coyote_timer: float = 0.0
                var buffer_timer: float = 0.0

                func tick(delta: float, grounded: bool, jump_pressed: bool, coyote_max := 0.12, buffer_max := 0.12) -> bool:
                    coyote_timer = coyote_max if grounded else max(coyote_timer - delta, 0.0)
                    buffer_timer = buffer_max if jump_pressed else max(buffer_timer - delta, 0.0)
                    if coyote_timer > 0.0 and buffer_timer > 0.0:
                        coyote_timer = 0.0
                        buffer_timer = 0.0
                        return true
                    return false
                """
        },
        new()
        {
            Slug = "unity-trauma-shake",
            Title = "Unity Trauma-Squared Camera Shake",
            Category = "Juice",
            Engine = EngineKind.Unity,
            Language = LanguageKind.CSharp,
            EngineVersion = "Unity 2022.3 LTS / Unity 6",
            FileName = "CameraTraumaShake.cs",
            SetupNotes = "Attach to a Camera child holder (not the root follow transform) so shake offsets don't fight camera follow.",
            Description = "Squaring trauma (shake = trauma * trauma) creates punchy impacts that decay smoothly.",
            TagsCsv = "unity,camera,shake,trauma,juice",
            CodeRaw = """
                using UnityEngine;

                public class CameraTraumaShake : MonoBehaviour
                {
                    [SerializeField] private float maxOffset = 0.45f;
                    [SerializeField] private float decayRate = 1.8f;
                    private float _trauma;

                    public void AddTrauma(float amount) => _trauma = Mathf.Clamp01(_trauma + amount);

                    private void LateUpdate()
                    {
                        float shake = _trauma * _trauma;
                        float x = (Mathf.PerlinNoise(Time.time * 25f, 0f) * 2f - 1f) * maxOffset * shake;
                        float y = (Mathf.PerlinNoise(0f, Time.time * 25f) * 2f - 1f) * maxOffset * shake;
                        transform.localPosition = new Vector3(x, y, 0f);
                        _trauma = Mathf.Max(0f, _trauma - decayRate * Time.deltaTime);
                    }
                }
                """
        },
        new()
        {
            Slug = "glsl-hit-flash",
            Title = "2D Sprite Hit-Flash Fragment Shader",
            Category = "Shaders",
            Engine = EngineKind.Godot,
            Language = LanguageKind.GLSL,
            EngineVersion = "Godot 4.3+ (.gdshader)",
            FileName = "hit_flash.gdshader",
            SetupNotes = "Assign ShaderMaterial to Sprite2D and tween shader_parameter/flash_amount from 1.0 to 0.0 on damage.",
            Description = "Blends sprite RGB toward pure white while preserving alpha transparency.",
            TagsCsv = "glsl,shader,godot,flash,combat",
            CodeRaw = """
                shader_type canvas_item;

                uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;
                uniform vec4 flash_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);

                void fragment() {
                    vec4 tex = texture(TEXTURE, UV);
                    COLOR = vec4(mix(tex.rgb, flash_color.rgb, flash_amount), tex.a);
                }
                """
        },
        new()
        {
            Slug = "fixed-timestep-accumulator",
            Title = "Deterministic Fixed-Timestep Accumulator",
            Category = "Architecture",
            Engine = EngineKind.MonoGame,
            Language = LanguageKind.CSharp,
            EngineVersion = ".NET 10 / Custom Loops",
            FileName = "FixedTimestepLoop.cs",
            SetupNotes = "Clamps delta time at 0.25s to prevent spiral-of-death lag spikes when window focus is lost.",
            Description = "Classic Gaffer-on-Games accumulator loop outputting normalized render alpha for smooth interpolation.",
            TagsCsv = "architecture,timestep,physics,determinism,csharp",
            CodeRaw = """
                public sealed class FixedTimestepLoop(float fixedStepSeconds = 1f / 60f)
                {
                    private float _accumulator;

                    public void Advance(float frameDelta, Action<float> stepPhysics, Action<float> render)
                    {
                        _accumulator += MathF.Min(frameDelta, 0.25f);
                        while (_accumulator >= fixedStepSeconds)
                        {
                            stepPhysics(fixedStepSeconds);
                            _accumulator -= fixedStepSeconds;
                        }
                        float alpha = _accumulator / fixedStepSeconds;
                        render(alpha);
                    }
                }
                """
        },
        new()
        {
            Slug = "generic-object-pool",
            Title = "Zero-Allocation Generic Object Pool",
            Category = "Performance",
            Engine = EngineKind.Unity,
            Language = LanguageKind.CSharp,
            EngineVersion = "Unity 2022.3 LTS / .NET 10",
            FileName = "FastObjectPool.cs",
            SetupNotes = "Pre-warm during scene load so runtime Rent/Return allocates zero heap bytes.",
            Description = "Stack-backed pre-warmed object pool with optional reset callback to eliminate GC stalls during bullet-hell or VFX bursts.",
            TagsCsv = "pooling,gc,performance,csharp,unity",
            CodeRaw = """
                public sealed class FastObjectPool<T> where T : class
                {
                    private readonly Stack<T> _pool;
                    private readonly Func<T> _factory;
                    private readonly Action<T>? _onReset;

                    public FastObjectPool(Func<T> factory, int prewarmCount, Action<T>? onReset = null)
                    {
                        _factory = factory;
                        _onReset = onReset;
                        _pool = new Stack<T>(prewarmCount);
                        for (int i = 0; i < prewarmCount; i++)
                            _pool.Push(_factory());
                    }

                    public T Rent() => _pool.Count > 0 ? _pool.Pop() : _factory();

                    public void Return(T item)
                    {
                        _onReset?.Invoke(item);
                        _pool.Push(item);
                    }
                }
                """
        },
        new()
        {
            Slug = "spatial-hash-grid-2d",
            Title = "Uniform 2D Spatial Hash Cell Key",
            Category = "Physics",
            Engine = EngineKind.EngineAgnostic,
            Language = LanguageKind.Cpp,
            EngineVersion = "C++20 / Custom Engines",
            FileName = "SpatialHash.hpp",
            SetupNotes = "Set CellSize slightly larger than your largest common collider diameter for O(1) broadphase queries.",
            Description = "Packs 2D world grid coordinates into a 64-bit spatial bucket key for fast broadphase proximity checks without tree rebalancing.",
            TagsCsv = "physics,broadphase,spatial-hash,cpp,optimization",
            CodeRaw = """
                #include <cstdint>
                #include <cmath>

                inline std::uint64_t PackCellKey(float worldX, float worldY, float cellSize)
                {
                    const auto gx = static_cast<std::int32_t>(std::floor(worldX / cellSize));
                    const auto gy = static_cast<std::int32_t>(std::floor(worldY / cellSize));
                    return (static_cast<std::uint64_t>(static_cast<std::uint32_t>(gx)) << 32)
                         | static_cast<std::uint64_t>(static_cast<std::uint32_t>(gy));
                }
                """
        },
        new()
        {
            Slug = "godot-input-buffer-action",
            Title = "GDScript Action Input Buffer Ring",
            Category = "Input",
            Engine = EngineKind.Godot,
            Language = LanguageKind.GDScript,
            EngineVersion = "Godot 4.3+",
            FileName = "input_buffer.gd",
            SetupNotes = "Instantiate inside your player controller to queue dodge/attack/jump presses during animation recovery frames.",
            Description = "Stores recent player action timestamps so inputs pressed slightly before lockouts end still execute reliably.",
            TagsCsv = "input,buffer,gdscript,godot,combat",
            CodeRaw = """
                class_name ActionInputBuffer
                extends RefCounted

                var _timestamps: Dictionary = {}

                func record(action: StringName, now_sec: float) -> void:
                    _timestamps[action] = now_sec

                func consume_if_recent(action: StringName, now_sec: float, window_sec: float = 0.14) -> bool:
                    var pressed_at: float = _timestamps.get(action, -999.0)
                    if now_sec - pressed_at <= window_sec:
                        _timestamps.erase(action)
                        return true
                    return false
                """
        }
    ];
}
