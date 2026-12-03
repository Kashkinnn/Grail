using System.IO.Compression;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Grail.Core.Entities;
using Grail.Core.Interfaces;

namespace Grail.Infrastructure.Services;

public sealed partial class ForgeService(IProjectTemplateRepository templates) : IForgeService
{
    private static readonly DateTimeOffset FixedTimestamp = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly HashSet<string> WindowsReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

    public bool ValidateProjectName(string projectName, out string? error)
    {
        if (string.IsNullOrWhiteSpace(projectName))
        {
            error = "Project name is required.";
            return false;
        }

        if (!ProjectNameRegex().IsMatch(projectName))
        {
            error = "Project name must start with a letter, be 2-41 characters, and contain only letters, digits, or underscores.";
            return false;
        }

        if (WindowsReservedNames.Contains(projectName))
        {
            error = $"'{projectName}' is a reserved operating system device name and cannot be used.";
            return false;
        }

        error = null;
        return true;
    }

    public async Task<ForgeArchiveResult> BuildArchiveAsync(string templateSlug, string projectName, CancellationToken ct = default)
    {
        if (!ValidateProjectName(projectName, out var nameError))
        {
            return new ForgeArchiveResult(false, "", [], "", nameError);
        }

        var template = await templates.GetBySlugAsync(templateSlug, ct);
        if (template is null)
        {
            return new ForgeArchiveResult(false, "", [], "", $"Template '{templateSlug}' was not found.");
        }

        var files = BuildTemplateFiles(template, projectName);

        // Validate every entry path against zip-slip / traversal
        var normalizedFiles = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (rawPath, content) in files)
        {
            var safePath = ValidateArchiveEntryPath($"{projectName}/{rawPath}");
            normalizedFiles[safePath] = content;
        }

        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (entryPath, content) in normalizedFiles)
            {
                var entry = zip.CreateEntry(entryPath, CompressionLevel.Optimal);
                entry.LastWriteTime = FixedTimestamp;
                await using var entryStream = entry.Open();
                var bytes = Encoding.UTF8.GetBytes(content.Replace("\r\n", "\n"));
                await entryStream.WriteAsync(bytes, ct);
            }
        }

        var zipBytes = ms.ToArray();
        var sha256 = Convert.ToHexStringLower(SHA256.HashData(zipBytes));
        var fileName = $"{projectName}-{template.Slug}.zip";

        return new ForgeArchiveResult(true, fileName, zipBytes, sha256);
    }

    public static string ValidateArchiveEntryPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new SecurityException("Archive entry path cannot be empty.");

        var normalized = path.Replace('\\', '/').TrimStart('/');
        if (normalized.Contains("..") || normalized.Contains(':'))
            throw new SecurityException($"Unsafe archive path detected: {path}");

        return normalized;
    }

    public static string GenerateDeterministicUnityGuid(string projectName, string relativePath)
    {
        var input = Encoding.UTF8.GetBytes($"{projectName}:{relativePath.Replace('\\', '/')}");
        var hash = SHA256.HashData(input);
        return Convert.ToHexStringLower(hash)[..32];
    }

    private static Dictionary<string, string> BuildTemplateFiles(ProjectTemplate template, string projectName)
    {
        var files = template.Slug switch
        {
            "godot-2d-platformer" => BuildGodotPlatformer(projectName),
            "unity-2d-platformer" => BuildUnityPlatformer(projectName),
            "godot-top-down" => BuildGodotTopDown(projectName),
            "unity-top-down" => BuildUnityTopDown(projectName),
            "unity-third-person" => BuildUnityThirdPerson(projectName),
            "unreal-third-person" => BuildUnrealThirdPerson(projectName),
            "csharp-finite-state-machine" => BuildCSharpFsm(projectName),
            "monogame-basic-project" => BuildMonoGameBasic(projectName),
            _ => new Dictionary<string, string>()
        };

        files["README.md"] = BuildReadme(template, projectName);
        files["LICENSE"] = MitLicenseText();
        return files;
    }

    private static Dictionary<string, string> BuildGodotPlatformer(string projectName) => new()
    {
        ["project.godot"] = $$"""
            ; Engine configuration file.
            config_version=5

            [application]
            config/name="{{projectName}}"
            run/main_scene="res://scenes/main.tscn"
            config/features=PackedStringArray("4.3", "Forward Plus")
            config/icon="res://assets/icon.svg"

            [input]
            move_left={
            "deadzone": 0.2,
            "events": [Object(InputEventKey,"resource_local_to_scene":false,"resource_name":"","device":-1,"window_id":0,"alt_pressed":false,"shift_pressed":false,"ctrl_pressed":false,"meta_pressed":false,"pressed":false,"keycode":65,"physical_keycode":0,"key_label":0,"unicode":97,"location":0,"echo":false,"script":null)]
            }
            move_right={
            "deadzone": 0.2,
            "events": [Object(InputEventKey,"resource_local_to_scene":false,"resource_name":"","device":-1,"window_id":0,"alt_pressed":false,"shift_pressed":false,"ctrl_pressed":false,"meta_pressed":false,"pressed":false,"keycode":68,"physical_keycode":0,"key_label":0,"unicode":100,"location":0,"echo":false,"script":null)]
            }
            jump={
            "deadzone": 0.2,
            "events": [Object(InputEventKey,"resource_local_to_scene":false,"resource_name":"","device":-1,"window_id":0,"alt_pressed":false,"shift_pressed":false,"ctrl_pressed":false,"meta_pressed":false,"pressed":false,"keycode":32,"physical_keycode":0,"key_label":0,"unicode":32,"location":0,"echo":false,"script":null)]
            }
            """,
        ["assets/icon.svg"] = """
            <svg xmlns="http://www.w3.org/2000/svg" width="128" height="128" viewBox="0 0 128 128">
              <rect width="128" height="128" rx="20" fill="#18181b"/>
              <rect x="28" y="28" width="72" height="72" rx="12" fill="#d4af37"/>
            </svg>
            """,
        ["scripts/player_controller.gd"] = """
            extends CharacterBody2D

            @export var move_speed: float = 280.0
            @export var jump_velocity: float = -440.0
            @export var coyote_time: float = 0.12
            @export var jump_buffer_time: float = 0.12

            var _coyote_timer: float = 0.0
            var _jump_buffer_timer: float = 0.0

            func _physics_process(delta: float) -> void:
                if not is_on_floor():
                    velocity += get_gravity() * delta
                    _coyote_timer = max(_coyote_timer - delta, 0.0)
                else:
                    _coyote_timer = coyote_time

                if Input.is_action_just_pressed("jump"):
                    _jump_buffer_timer = jump_buffer_time
                else:
                    _jump_buffer_timer = max(_jump_buffer_timer - delta, 0.0)

                if _jump_buffer_timer > 0.0 and _coyote_timer > 0.0:
                    velocity.y = jump_velocity
                    _coyote_timer = 0.0
                    _jump_buffer_timer = 0.0

                var direction := Input.get_axis("move_left", "move_right")
                velocity.x = direction * move_speed
                move_and_slide()
            """,
        ["scenes/player.tscn"] = """
            [gd_scene load_steps=3 format=3]

            [ext_resource type="Script" path="res://scripts/player_controller.gd" id="1_script"]
            [ext_resource type="Texture2D" path="res://assets/icon.svg" id="2_icon"]

            [sub_resource type="RectangleShape2D" id="RectangleShape2D_1"]
            size = Vector2(48, 48)

            [node name="Player" type="CharacterBody2D"]
            script = ExtResource("1_script")

            [node name="Sprite2D" type="Sprite2D" parent="."]
            scale = Vector2(0.375, 0.375)
            texture = ExtResource("2_icon")

            [node name="CollisionShape2D" type="CollisionShape2D" parent="."]
            shape = SubResource("RectangleShape2D_1")

            [node name="Camera2D" type="Camera2D" parent="."]
            position_smoothing_enabled = true
            """,
        ["scenes/main.tscn"] = """
            [gd_scene load_steps=3 format=3]

            [ext_resource type="PackedScene" path="res://scenes/player.tscn" id="1_player"]

            [sub_resource type="RectangleShape2D" id="RectangleShape2D_floor"]
            size = Vector2(960, 48)

            [node name="Main" type="Node2D"]

            [node name="Player" parent="." instance=ExtResource("1_player")]
            position = Vector2(0, -120)

            [node name="Floor" type="StaticBody2D" parent="."]
            position = Vector2(0, 100)

            [node name="CollisionShape2D" type="CollisionShape2D" parent="Floor"]
            shape = SubResource("RectangleShape2D_floor")
            """
    };

    private static Dictionary<string, string> BuildGodotTopDown(string projectName) => new()
    {
        ["project.godot"] = $"""
            ; Engine configuration file.
            config_version=5

            [application]
            config/name="{projectName}"
            run/main_scene="res://scenes/main.tscn"
            config/features=PackedStringArray("4.3", "Forward Plus")
            config/icon="res://assets/icon.svg"
            """,
        ["assets/icon.svg"] = """
            <svg xmlns="http://www.w3.org/2000/svg" width="128" height="128" viewBox="0 0 128 128">
              <rect width="128" height="128" rx="20" fill="#18181b"/>
              <circle cx="64" cy="64" r="32" fill="#d4af37"/>
            </svg>
            """,
        ["scripts/top_down_controller.gd"] = """
            extends CharacterBody2D

            @export var max_speed: float = 260.0
            @export var acceleration: float = 1800.0
            @export var friction: float = 1400.0

            func _physics_process(delta: float) -> void:
                var input_vec := Input.get_vector("ui_left", "ui_right", "ui_up", "ui_down")
                if input_vec != Vector2.ZERO:
                    velocity = velocity.move_toward(input_vec * max_speed, acceleration * delta)
                else:
                    velocity = velocity.move_toward(Vector2.ZERO, friction * delta)

                move_and_slide()
            """,
        ["scenes/player.tscn"] = """
            [gd_scene load_steps=3 format=3]

            [ext_resource type="Script" path="res://scripts/top_down_controller.gd" id="1_script"]
            [ext_resource type="Texture2D" path="res://assets/icon.svg" id="2_icon"]

            [sub_resource type="CircleShape2D" id="CircleShape2D_1"]
            radius = 22.0

            [node name="Player" type="CharacterBody2D"]
            script = ExtResource("1_script")

            [node name="Sprite2D" type="Sprite2D" parent="."]
            scale = Vector2(0.375, 0.375)
            texture = ExtResource("2_icon")

            [node name="CollisionShape2D" type="CollisionShape2D" parent="."]
            shape = SubResource("CircleShape2D_1")
            """,
        ["scenes/main.tscn"] = """
            [gd_scene load_steps=2 format=3]

            [ext_resource type="PackedScene" path="res://scenes/player.tscn" id="1_player"]

            [node name="Main" type="Node2D"]

            [node name="Player" parent="." instance=ExtResource("1_player")]
            """
    };

    private static Dictionary<string, string> BuildUnityPlatformer(string projectName)
    {
        var files = new Dictionary<string, string>
        {
            ["Packages/manifest.json"] = """
                {
                  "dependencies": {
                    "com.unity.inputsystem": "1.7.0",
                    "com.unity.2d.sprite": "1.0.0",
                    "com.unity.modules.physics2d": "1.0.0"
                  }
                }
                """,
            ["ProjectSettings/ProjectVersion.txt"] = "m_EditorVersion: 2022.3.40f1\n",
            [$"Assets/Scripts/{projectName}.Game.asmdef"] = $$"""
                {
                  "name": "{{projectName}}.Game",
                  "rootNamespace": "{{projectName}}",
                  "references": [],
                  "autoReferenced": true
                }
                """,
            ["Assets/Scripts/PlayerController2D.cs"] = $$"""
                using UnityEngine;

                namespace {{projectName}}
                {
                    [RequireComponent(typeof(Rigidbody2D))]
                    public class PlayerController2D : MonoBehaviour
                    {
                        [SerializeField] private float moveSpeed = 7f;
                        [SerializeField] private float jumpForce = 13f;
                        [SerializeField] private float coyoteTime = 0.12f;
                        [SerializeField] private float jumpBufferTime = 0.12f;
                        [SerializeField] private Transform groundCheck = null!;
                        [SerializeField] private LayerMask groundLayer;

                        private Rigidbody2D _rb = null!;
                        private float _coyoteCounter;
                        private float _jumpBufferCounter;
                        private float _moveInput;

                        private void Awake() => _rb = GetComponent<Rigidbody2D>();

                        private void Update()
                        {
                            _moveInput = Input.GetAxisRaw("Horizontal");
                            bool grounded = groundCheck != null && Physics2D.OverlapCircle(groundCheck.position, 0.15f, groundLayer);

                            _coyoteCounter = grounded ? coyoteTime : Mathf.Max(0f, _coyoteCounter - Time.deltaTime);
                            _jumpBufferCounter = Input.GetButtonDown("Jump")
                                ? jumpBufferTime
                                : Mathf.Max(0f, _jumpBufferCounter - Time.deltaTime);

                            if (_jumpBufferCounter > 0f && _coyoteCounter > 0f)
                            {
                                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce);
                                _coyoteCounter = 0f;
                                _jumpBufferCounter = 0f;
                            }
                        }

                        private void FixedUpdate()
                        {
                            _rb.linearVelocity = new Vector2(_moveInput * moveSpeed, _rb.linearVelocity.y);
                        }
                    }
                }
                """
        };

        AddUnityMetaFiles(files, projectName);
        return files;
    }

    private static Dictionary<string, string> BuildUnityTopDown(string projectName)
    {
        var files = new Dictionary<string, string>
        {
            ["Packages/manifest.json"] = """
                {
                  "dependencies": {
                    "com.unity.2d.sprite": "1.0.0",
                    "com.unity.modules.physics2d": "1.0.0"
                  }
                }
                """,
            ["ProjectSettings/ProjectVersion.txt"] = "m_EditorVersion: 2022.3.40f1\n",
            [$"Assets/Scripts/{projectName}.Game.asmdef"] = $$"""
                {
                  "name": "{{projectName}}.Game",
                  "rootNamespace": "{{projectName}}",
                  "autoReferenced": true
                }
                """,
            ["Assets/Scripts/TopDownController2D.cs"] = $$"""
                using UnityEngine;

                namespace {{projectName}}
                {
                    [RequireComponent(typeof(Rigidbody2D))]
                    public class TopDownController2D : MonoBehaviour
                    {
                        [SerializeField] private float moveSpeed = 6f;
                        [SerializeField] private float smoothing = 14f;

                        private Rigidbody2D _rb = null!;
                        private Vector2 _input;
                        private Vector2 _currentVelocity;

                        private void Awake()
                        {
                            _rb = GetComponent<Rigidbody2D>();
                            _rb.gravityScale = 0f;
                        }

                        private void Update()
                        {
                            _input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).normalized;
                        }

                        private void FixedUpdate()
                        {
                            Vector2 target = _input * moveSpeed;
                            _currentVelocity = Vector2.Lerp(_currentVelocity, target, smoothing * Time.fixedDeltaTime);
                            _rb.linearVelocity = _currentVelocity;
                        }
                    }
                }
                """
        };

        AddUnityMetaFiles(files, projectName);
        return files;
    }

    private static Dictionary<string, string> BuildUnityThirdPerson(string projectName)
    {
        var files = new Dictionary<string, string>
        {
            ["Packages/manifest.json"] = """
                {
                  "dependencies": {
                    "com.unity.modules.physics": "1.0.0"
                  }
                }
                """,
            ["ProjectSettings/ProjectVersion.txt"] = "m_EditorVersion: 2022.3.40f1\n",
            [$"Assets/Scripts/{projectName}.Game.asmdef"] = $$"""
                {
                  "name": "{{projectName}}.Game",
                  "rootNamespace": "{{projectName}}",
                  "autoReferenced": true
                }
                """,
            ["Assets/Scripts/ThirdPersonMover.cs"] = $$"""
                using UnityEngine;

                namespace {{projectName}}
                {
                    [RequireComponent(typeof(CharacterController))]
                    public class ThirdPersonMover : MonoBehaviour
                    {
                        [SerializeField] private float moveSpeed = 6f;
                        [SerializeField] private float turnSmoothTime = 0.1f;
                        [SerializeField] private float gravity = -19.62f;
                        [SerializeField] private Transform cameraTransform = null!;

                        private CharacterController _controller = null!;
                        private float _turnSmoothVelocity;
                        private float _verticalVelocity;

                        private void Awake() => _controller = GetComponent<CharacterController>();

                        private void Update()
                        {
                            Vector3 inputDir = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical")).normalized;
                            if (_controller.isGrounded && _verticalVelocity < 0f)
                                _verticalVelocity = -2f;

                            _verticalVelocity += gravity * Time.deltaTime;
                            Vector3 move = Vector3.up * _verticalVelocity;

                            if (inputDir.sqrMagnitude >= 0.01f)
                            {
                                float camYaw = cameraTransform != null ? cameraTransform.eulerAngles.y : 0f;
                                float targetAngle = Mathf.Atan2(inputDir.x, inputDir.z) * Mathf.Rad2Deg + camYaw;
                                float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref _turnSmoothVelocity, turnSmoothTime);
                                transform.rotation = Quaternion.Euler(0f, angle, 0f);

                                Vector3 moveDir = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;
                                move += moveDir.normalized * moveSpeed;
                            }

                            _controller.Move(move * Time.deltaTime);
                        }
                    }
                }
                """
        };

        AddUnityMetaFiles(files, projectName);
        return files;
    }

    private static void AddUnityMetaFiles(Dictionary<string, string> files, string projectName)
    {
        var keys = files.Keys.Where(k => k.StartsWith("Assets/", StringComparison.Ordinal)).ToList();
        var folders = new HashSet<string>(StringComparer.Ordinal);

        foreach (var filePath in keys)
        {
            var guid = GenerateDeterministicUnityGuid(projectName, filePath);
            files[$"{filePath}.meta"] = $"fileFormatVersion: 2\nguid: {guid}\n";

            var parts = filePath.Split('/');
            for (int i = 1; i < parts.Length; i++)
            {
                folders.Add(string.Join('/', parts.Take(i)));
            }
        }

        foreach (var folder in folders)
        {
            if (folder == "Assets") continue;
            var guid = GenerateDeterministicUnityGuid(projectName, folder);
            files[$"{folder}.meta"] = $"fileFormatVersion: 2\nguid: {guid}\nfolderAsset: yes\n";
        }
    }

    private static Dictionary<string, string> BuildUnrealThirdPerson(string projectName)
    {
        var upper = projectName.ToUpperInvariant();
        return new()
        {
            [$"{projectName}.uproject"] = $$"""
                {
                  "FileVersion": 3,
                  "EngineAssociation": "5.4",
                  "Category": "",
                  "Description": "Generated by THE GRAIL Project Forge",
                  "Modules": [
                    {
                      "Name": "{{projectName}}",
                      "Type": "Runtime",
                      "LoadingPhase": "Default"
                    }
                  ]
                }
                """,
            [$"Source/{projectName}.Target.cs"] = $$"""
                using UnrealBuildTool;

                public class {{projectName}}Target : TargetRules
                {
                    public {{projectName}}Target(TargetInfo Target) : base(Target)
                    {
                        Type = TargetType.Game;
                        DefaultBuildSettings = BuildSettingsVersion.V5;
                        IncludeOrderVersion = EngineIncludeOrderVersion.Unreal5_4;
                        ExtraModuleNames.Add("{{projectName}}");
                    }
                }
                """,
            [$"Source/{projectName}Editor.Target.cs"] = $$"""
                using UnrealBuildTool;

                public class {{projectName}}EditorTarget : TargetRules
                {
                    public {{projectName}}EditorTarget(TargetInfo Target) : base(Target)
                    {
                        Type = TargetType.Editor;
                        DefaultBuildSettings = BuildSettingsVersion.V5;
                        IncludeOrderVersion = EngineIncludeOrderVersion.Unreal5_4;
                        ExtraModuleNames.Add("{{projectName}}");
                    }
                }
                """,
            [$"Source/{projectName}/{projectName}.Build.cs"] = $$"""
                using UnrealBuildTool;

                public class {{projectName}} : ModuleRules
                {
                    public {{projectName}}(ReadOnlyTargetRules Target) : base(Target)
                    {
                        PCHUsage = PCHUsageMode.UseExplicitOrSharedPCHs;
                        PublicDependencyModuleNames.AddRange(new string[] { "Core", "CoreUObject", "Engine", "InputCore" });
                    }
                }
                """,
            [$"Source/{projectName}/{projectName}.h"] = "#pragma once\n\n#include \"CoreMinimal.h\"\n",
            [$"Source/{projectName}/{projectName}.cpp"] = $$"""
                #include "{{projectName}}.h"
                #include "Modules/ModuleManager.h"

                IMPLEMENT_PRIMARY_GAME_MODULE(FDefaultGameModuleImpl, {{projectName}}, "{{projectName}}");
                """,
            [$"Source/{projectName}/GrailCharacter.h"] = $$"""
                #pragma once

                #include "CoreMinimal.h"
                #include "GameFramework/Character.h"
                #include "GrailCharacter.generated.h"

                UCLASS()
                class {{upper}}_API AGrailCharacter : public ACharacter
                {
                    GENERATED_BODY()

                public:
                    AGrailCharacter();

                    void MoveForward(float Value);
                    void MoveRight(float Value);
                };
                """,
            [$"Source/{projectName}/GrailCharacter.cpp"] = $$"""
                #include "GrailCharacter.h"

                AGrailCharacter::AGrailCharacter()
                {
                    bUseControllerRotationYaw = false;
                }

                void AGrailCharacter::MoveForward(float Value)
                {
                    if (Controller != nullptr && Value != 0.0f)
                    {
                        const FRotator YawRotation(0.f, Controller->GetControlRotation().Yaw, 0.f);
                        const FVector Direction = FRotationMatrix(YawRotation).GetUnitAxis(EAxis::X);
                        AddMovementInput(Direction, Value);
                    }
                }

                void AGrailCharacter::MoveRight(float Value)
                {
                    if (Controller != nullptr && Value != 0.0f)
                    {
                        const FRotator YawRotation(0.f, Controller->GetControlRotation().Yaw, 0.f);
                        const FVector Direction = FRotationMatrix(YawRotation).GetUnitAxis(EAxis::Y);
                        AddMovementInput(Direction, Value);
                    }
                }
                """
        };
    }

    private static Dictionary<string, string> BuildCSharpFsm(string projectName) => new()
    {
        [$"{projectName}.csproj"] = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>Exe</OutputType>
                <TargetFramework>net10.0</TargetFramework>
                <ImplicitUsings>enable</ImplicitUsings>
                <Nullable>enable</Nullable>
              </PropertyGroup>
            </Project>
            """,
        ["IState.cs"] = $$"""
            namespace {{projectName}};

            public interface IState
            {
                string Name { get; }
                void Enter();
                void Update(float deltaTime);
                void Exit();
            }
            """,
        ["StateMachine.cs"] = $$"""
            namespace {{projectName}};

            public sealed class StateMachine
            {
                public IState? CurrentState { get; private set; }

                public void TransitionTo(IState nextState)
                {
                    if (ReferenceEquals(CurrentState, nextState))
                        return;

                    CurrentState?.Exit();
                    CurrentState = nextState;
                    CurrentState.Enter();
                }

                public void Update(float deltaTime)
                {
                    CurrentState?.Update(deltaTime);
                }
            }
            """,
        ["PlayerStates.cs"] = $$"""
            namespace {{projectName}};

            public sealed class IdleState : IState
            {
                public string Name => "Idle";
                public void Enter() => Console.WriteLine("[FSM] -> Idle");
                public void Update(float deltaTime) { }
                public void Exit() => Console.WriteLine("[FSM] <- Idle");
            }

            public sealed class RunState : IState
            {
                public string Name => "Run";
                public void Enter() => Console.WriteLine("[FSM] -> Run");
                public void Update(float deltaTime) => Console.WriteLine($"[FSM] Running ({deltaTime:F3}s)");
                public void Exit() => Console.WriteLine("[FSM] <- Run");
            }

            public sealed class JumpState : IState
            {
                public string Name => "Jump";
                public void Enter() => Console.WriteLine("[FSM] -> Jump");
                public void Update(float deltaTime) => Console.WriteLine($"[FSM] Airborne ({deltaTime:F3}s)");
                public void Exit() => Console.WriteLine("[FSM] <- Jump");
            }
            """,
        ["Program.cs"] = $$"""
            using {{projectName}};

            var fsm = new StateMachine();
            var idle = new IdleState();
            var run = new RunState();
            var jump = new JumpState();

            fsm.TransitionTo(idle);
            fsm.TransitionTo(run);
            fsm.Update(0.016f);
            fsm.TransitionTo(jump);
            fsm.Update(0.016f);
            fsm.TransitionTo(idle);
            """
    };

    private static Dictionary<string, string> BuildMonoGameBasic(string projectName) => new()
    {
        [$"{projectName}.csproj"] = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>WinExe</OutputType>
                <TargetFramework>net10.0</TargetFramework>
                <ImplicitUsings>enable</ImplicitUsings>
                <Nullable>enable</Nullable>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="MonoGame.Framework.DesktopGL" Version="3.8.2.1105" />
              </ItemGroup>
            </Project>
            """,
        ["Program.cs"] = $$"""
            using var game = new {{projectName}}.Game1();
            game.Run();
            """,
        ["Game1.cs"] = $$"""
            using Microsoft.Xna.Framework;
            using Microsoft.Xna.Framework.Graphics;
            using Microsoft.Xna.Framework.Input;

            namespace {{projectName}};

            public class Game1 : Game
            {
                private readonly GraphicsDeviceManager _graphics;
                private SpriteBatch _spriteBatch = null!;
                private Texture2D _pixel = null!;
                private Vector2 _playerPos = new(120, 200);
                private const float MoveSpeed = 240f;

                public Game1()
                {
                    _graphics = new GraphicsDeviceManager(this);
                    Content.RootDirectory = "Content";
                    IsMouseVisible = true;
                }

                protected override void LoadContent()
                {
                    _spriteBatch = new SpriteBatch(GraphicsDevice);
                    _pixel = new Texture2D(GraphicsDevice, 1, 1);
                    _pixel.SetData([Color.Gold]);
                }

                protected override void Update(GameTime gameTime)
                {
                    var kb = Keyboard.GetState();
                    if (kb.IsKeyDown(Keys.Escape))
                        Exit();

                    float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
                    Vector2 dir = Vector2.Zero;
                    if (kb.IsKeyDown(Keys.A) || kb.IsKeyDown(Keys.Left)) dir.X -= 1;
                    if (kb.IsKeyDown(Keys.D) || kb.IsKeyDown(Keys.Right)) dir.X += 1;
                    if (kb.IsKeyDown(Keys.W) || kb.IsKeyDown(Keys.Up)) dir.Y -= 1;
                    if (kb.IsKeyDown(Keys.S) || kb.IsKeyDown(Keys.Down)) dir.Y += 1;

                    if (dir != Vector2.Zero)
                    {
                        dir.Normalize();
                        _playerPos += dir * MoveSpeed * dt;
                    }

                    base.Update(gameTime);
                }

                protected override void Draw(GameTime gameTime)
                {
                    GraphicsDevice.Clear(new Color(24, 24, 27));
                    _spriteBatch.Begin();
                    _spriteBatch.Draw(_pixel, new Rectangle((int)_playerPos.X, (int)_playerPos.Y, 32, 32), Color.White);
                    _spriteBatch.End();
                    base.Draw(gameTime);
                }
            }
            """,
        ["Content/Content.mgcb"] = """
            #----------------------------- Global Properties ----------------------------#
            /outputDir:bin/$(Platform)
            /intermediateDir:obj/$(Platform)
            /platform:DesktopGL
            /config:
            /profile:Reach
            /compress:False
            """
    };

    private static string BuildReadme(ProjectTemplate template, string projectName) => $"""
        # {projectName} — {template.Title}

        Generated by **THE GRAIL Project Forge**

        - **Engine:** {template.Engine} ({template.EngineVersion})
        - **Language:** {template.Language}
        - **Validation Status:** {template.ValidationStatus} — {template.ValidationNote}
        - **Asset License:** {template.AssetLicense}

        ## Setup Instructions
        {template.SetupInstructions}

        ## Controls
        {template.Controls}
        """;

    private static string MitLicenseText() => """
        MIT License

        Copyright (c) 2026 THE GRAIL Contributors

        Permission is hereby granted, free of charge, to any person obtaining a copy
        of this software and associated documentation files (the "Software"), to deal
        in the Software without restriction, including without limitation the rights
        to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
        copies of the Software, and to permit persons to whom the Software is
        furnished to do so, subject to the following conditions:

        The above copyright notice and this permission notice shall be included in all
        copies or substantial portions of the Software.

        THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
        IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
        FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.
        """;

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9_]{1,40}$", RegexOptions.Compiled)]
    private static partial Regex ProjectNameRegex();
}
