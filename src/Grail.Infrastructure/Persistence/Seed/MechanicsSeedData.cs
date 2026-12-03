using Grail.Core.Entities;
using Grail.Core.Enums;

namespace Grail.Infrastructure.Persistence.Seed;

public static class MechanicsSeedData
{
    public static IReadOnlyList<Mechanic> GetAll() =>
    [
        new()
        {
            Slug = "2d-platformer-movement",
            Title = "2D Platformer Movement",
            Category = "Movement",
            Difficulty = DifficultyLevel.Beginner,
            Description = "Responsive horizontal acceleration/deceleration, gravity, coyote time, and jump buffering for 2D side-scrollers.",
            ExpectedResult = "Crisp, predictable lateral control with snappy stops, forgiving ledge jumps (coyote time), and buffered landing jumps.",
            InputConfiguration = "Horizontal axis (A/D or Left/Right) + Jump action (Space / W / Gamepad South).",
            ImplementationExplanation = "Separate input sampling from fixed-step velocity integration. Track a coyote timer while airborne and a jump buffer timer on jump press; trigger jump whenever both timers are > 0.",
            CommonMistakesJson = """["Multiplying velocity by delta inside Godot's move_and_slide()","Sampling GetButtonDown() inside Unity's FixedUpdate instead of Update()","Using identical gravity for rising and falling (floaty feel)"]""",
            VariationsJson = """["Variable jump height (cut upward velocity on button release)","Apex hang-time (reduce gravity near peak vertical velocity)","Ice/low-friction surface deceleration"]""",
            OfficialReferencesJson = """[{"Title":"Godot CharacterBody2D","Url":"https://docs.godotengine.org/en/stable/classes/class_characterbody2d.html","Source":"Godot Docs"},{"Title":"Unity Rigidbody2D","Url":"https://docs.unity3d.com/ScriptReference/Rigidbody2D.html","Source":"Unity Docs"}]""",
            RelatedDemoSlug = "platformer-controller",
            RelatedBlueprintSlug = "godot-platformer-player",
            TagsCsv = "platformer,2d,movement,coyote-time,jump-buffer",
            Implementations =
            [
                new MechanicImplementation
                {
                    Engine = EngineKind.Godot,
                    Language = LanguageKind.GDScript,
                    EngineVersion = "Godot 4.3+",
                    FileName = "scripts/player_controller.gd",
                    SceneHierarchyText = "Player (CharacterBody2D)\n├── Sprite2D\n├── CollisionShape2D\n└── Camera2D",
                    ComponentDescriptionsJson = """[{"Name":"CharacterBody2D","Purpose":"Kinematic 2D body with built-in slope/floor detection via move_and_slide()."},{"Name":"CollisionShape2D","Purpose":"Rectangle or Capsule collider matching character bounds."}]""",
                    SetupInstructions = "Attach to CharacterBody2D, define move_left/move_right/jump in Project Settings -> Input Map.",
                    CodeRaw = """
                        extends CharacterBody2D

                        @export var move_speed: float = 280.0
                        @export var accel: float = 2200.0
                        @export var jump_velocity: float = -440.0
                        @export var coyote_time: float = 0.12
                        @export var jump_buffer: float = 0.12

                        var _coyote: float = 0.0
                        var _buffer: float = 0.0

                        func _physics_process(delta: float) -> void:
                            if is_on_floor():
                                _coyote = coyote_time
                            else:
                                _coyote = max(_coyote - delta, 0.0)
                                velocity += get_gravity() * delta

                            if Input.is_action_just_pressed("jump"):
                                _buffer = jump_buffer
                            else:
                                _buffer = max(_buffer - delta, 0.0)

                            if _buffer > 0.0 and _coyote > 0.0:
                                velocity.y = jump_velocity
                                _coyote = 0.0
                                _buffer = 0.0

                            var dir := Input.get_axis("move_left", "move_right")
                            velocity.x = move_toward(velocity.x, dir * move_speed, accel * delta)
                            move_and_slide()
                        """
                },
                new MechanicImplementation
                {
                    Engine = EngineKind.Unity,
                    Language = LanguageKind.CSharp,
                    EngineVersion = "Unity 2022.3 LTS / Unity 6",
                    FileName = "Assets/Scripts/PlayerController2D.cs",
                    SceneHierarchyText = "Player (GameObject)\n├── SpriteRenderer\n├── Rigidbody2D\n├── CapsuleCollider2D\n└── GroundCheck (Transform)",
                    ComponentDescriptionsJson = """[{"Name":"Rigidbody2D","Purpose":"2D physics body; freeze Z rotation."},{"Name":"GroundCheck","Purpose":"Empty child transform at feet for OverlapCircle check."}]""",
                    SetupInstructions = "Attach to Player with Rigidbody2D (Freeze Rotation Z) and assign GroundCheck + Ground LayerMask.",
                    CodeRaw = """
                        using UnityEngine;

                        [RequireComponent(typeof(Rigidbody2D))]
                        public class PlayerController2D : MonoBehaviour
                        {
                            [SerializeField] private float moveSpeed = 7f;
                            [SerializeField] private float jumpForce = 13f;
                            [SerializeField] private float coyoteTime = 0.12f;
                            [SerializeField] private Transform groundCheck = null!;
                            [SerializeField] private LayerMask groundLayer;

                            private Rigidbody2D _rb = null!;
                            private float _coyoteCounter;
                            private float _moveInput;

                            private void Awake() => _rb = GetComponent<Rigidbody2D>();

                            private void Update()
                            {
                                _moveInput = Input.GetAxisRaw("Horizontal");
                                bool grounded = Physics2D.OverlapCircle(groundCheck.position, 0.15f, groundLayer);
                                _coyoteCounter = grounded ? coyoteTime : Mathf.Max(0f, _coyoteCounter - Time.deltaTime);

                                if (Input.GetButtonDown("Jump") && _coyoteCounter > 0f)
                                {
                                    _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce);
                                    _coyoteCounter = 0f;
                                }
                            }

                            private void FixedUpdate()
                            {
                                _rb.linearVelocity = new Vector2(_moveInput * moveSpeed, _rb.linearVelocity.y);
                            }
                        }
                        """
                },
                new MechanicImplementation
                {
                    Engine = EngineKind.MonoGame,
                    Language = LanguageKind.CSharp,
                    EngineVersion = "MonoGame 3.8.2+",
                    FileName = "PlatformerPlayer.cs",
                    SceneHierarchyText = "Game1\n└── PlatformerPlayer (Position, Velocity, Bounds)",
                    ComponentDescriptionsJson = """[{"Name":"PlatformerPlayer","Purpose":"Plain C# entity integrating velocity and AABB floor resolution."}]""",
                    SetupInstructions = "Call Update(dt, kb, platforms) inside Game1.Update().",
                    CodeRaw = """
                        using Microsoft.Xna.Framework;
                        using Microsoft.Xna.Framework.Input;

                        public sealed class PlatformerPlayer
                        {
                            public Vector2 Position;
                            public Vector2 Velocity;
                            public bool IsGrounded { get; private set; }
                            private float _coyoteTimer;

                            public void Update(float dt, KeyboardState kb, Rectangle floor)
                            {
                                float dir = (kb.IsKeyDown(Keys.D) ? 1f : 0f) - (kb.IsKeyDown(Keys.A) ? 1f : 0f);
                                Velocity.X = dir * 260f;
                                Velocity.Y += 980f * dt;

                                if (IsGrounded) _coyoteTimer = 0.12f;
                                else _coyoteTimer = MathF.Max(0f, _coyoteTimer - dt);

                                if (kb.IsKeyDown(Keys.Space) && _coyoteTimer > 0f)
                                {
                                    Velocity.Y = -420f;
                                    _coyoteTimer = 0f;
                                    IsGrounded = false;
                                }

                                Position += Velocity * dt;
                                if (Position.Y + 32 >= floor.Top)
                                {
                                    Position.Y = floor.Top - 32;
                                    Velocity.Y = 0f;
                                    IsGrounded = true;
                                }
                            }
                        }
                        """
                }
            ]
        },
        new()
        {
            Slug = "2d-top-down-movement",
            Title = "2D Top-Down Movement",
            Category = "Movement",
            Difficulty = DifficultyLevel.Beginner,
            Description = "Normalized 8-directional top-down movement with smooth acceleration, friction, and zero gravity.",
            ExpectedResult = "Consistent movement speed in all 8 directions (no 1.414x diagonal speed bug) with responsive start/stop.",
            InputConfiguration = "WASD / Arrow keys or Left Analog Stick (Input.get_vector in Godot).",
            ImplementationExplanation = "Read 2D input axes, clamp or normalize the vector so magnitude <= 1, then smoothly accelerate toward target velocity.",
            CommonMistakesJson = """["Forgetting to normalize diagonal input","Leaving gravityScale = 1 on Unity Rigidbody2D","Using delta-dependent Lerp without exponential decay"]""",
            VariationsJson = """["Mouse-aimed character rotation","4-directional grid-locked RPG movement","Knockback impulse blending"]""",
            OfficialReferencesJson = """[{"Title":"Godot Input.get_vector","Url":"https://docs.godotengine.org/en/stable/classes/class_input.html","Source":"Godot Docs"}]""",
            RelatedDemoSlug = "top-down-movement",
            RelatedBlueprintSlug = "unity-top-down-player",
            TagsCsv = "top-down,2d,movement,normalize,rpg",
            Implementations =
            [
                new MechanicImplementation
                {
                    Engine = EngineKind.Godot,
                    Language = LanguageKind.GDScript,
                    EngineVersion = "Godot 4.3+",
                    FileName = "scripts/top_down_controller.gd",
                    SceneHierarchyText = "Player (CharacterBody2D)\n├── Sprite2D\n└── CollisionShape2D",
                    ComponentDescriptionsJson = """[{"Name":"CharacterBody2D","Purpose":"Set Motion Mode to Floating for top-down games."}]""",
                    SetupInstructions = "Set CharacterBody2D Motion Mode = Floating in Inspector.",
                    CodeRaw = """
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
                        """
                },
                new MechanicImplementation
                {
                    Engine = EngineKind.Unity,
                    Language = LanguageKind.CSharp,
                    EngineVersion = "Unity 2022.3 LTS / Unity 6",
                    FileName = "Assets/Scripts/TopDownController2D.cs",
                    SceneHierarchyText = "Player (GameObject)\n├── SpriteRenderer\n├── Rigidbody2D (Gravity Scale = 0)\n└── CircleCollider2D",
                    ComponentDescriptionsJson = """[{"Name":"Rigidbody2D","Purpose":"Set Gravity Scale to 0 and Freeze Rotation Z."}]""",
                    SetupInstructions = "Attach to Player GameObject with Rigidbody2D.",
                    CodeRaw = """
                        using UnityEngine;

                        [RequireComponent(typeof(Rigidbody2D))]
                        public class TopDownController2D : MonoBehaviour
                        {
                            [SerializeField] private float moveSpeed = 6f;
                            private Rigidbody2D _rb = null!;
                            private Vector2 _input;

                            private void Awake()
                            {
                                _rb = GetComponent<Rigidbody2D>();
                                _rb.gravityScale = 0f;
                            }

                            private void Update()
                            {
                                _input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
                                if (_input.sqrMagnitude > 1f) _input.Normalize();
                            }

                            private void FixedUpdate() => _rb.linearVelocity = _input * moveSpeed;
                        }
                        """
                }
            ]
        },
        new()
        {
            Slug = "3d-first-person-movement",
            Title = "3D First-Person Movement",
            Category = "Movement",
            Difficulty = DifficultyLevel.Intermediate,
            Description = "Mouse-look yaw/pitch camera rig paired with camera-relative 3D ground movement and clamped pitch.",
            ExpectedResult = "Smooth 360-degree yaw rotation, pitch clamped to [-89°, +89°] to prevent gimbal flip, and grounded WASD strafing.",
            InputConfiguration = "Mouse Delta (look) + WASD (move) + Space (jump).",
            ImplementationExplanation = "Rotate the player body around Y (yaw) and the camera pivot around local X (pitch), clamping pitch. Project WASD input onto the body's forward/right XZ plane.",
            CommonMistakesJson = """["Not clamping vertical pitch (camera flips upside down)","Forgetting Cursor.lockState = CursorLockMode.Locked","Multiplying mouse delta by Time.deltaTime (mouse delta is already frame-scaled)"]""",
            VariationsJson = """["Head-bobbing sine offset","Air strafing / source-style acceleration","Crouch height interpolation"]""",
            OfficialReferencesJson = """[{"Title":"Unity CharacterController","Url":"https://docs.unity3d.com/ScriptReference/CharacterController.html","Source":"Unity Docs"}]""",
            RelatedDemoSlug = null,
            RelatedBlueprintSlug = null,
            TagsCsv = "fps,3d,first-person,mouselook,camera",
            Implementations =
            [
                new MechanicImplementation
                {
                    Engine = EngineKind.Unity,
                    Language = LanguageKind.CSharp,
                    EngineVersion = "Unity 2022.3 LTS / Unity 6",
                    FileName = "Assets/Scripts/FirstPersonController.cs",
                    SceneHierarchyText = "Player (CharacterController)\n└── CameraPivot (Transform)\n    └── Main Camera",
                    ComponentDescriptionsJson = """[{"Name":"CharacterController","Purpose":"Capsule-based 3D sliding collision without rigidbody tipping."}]""",
                    SetupInstructions = "Assign CameraPivot child transform in Inspector.",
                    CodeRaw = """
                        using UnityEngine;

                        [RequireComponent(typeof(CharacterController))]
                        public class FirstPersonController : MonoBehaviour
                        {
                            [SerializeField] private Transform cameraPivot = null!;
                            [SerializeField] private float moveSpeed = 6f;
                            [SerializeField] private float sensitivity = 2f;

                            private CharacterController _cc = null!;
                            private float _pitch;
                            private float _verticalVel;

                            private void Awake()
                            {
                                _cc = GetComponent<CharacterController>();
                                Cursor.lockState = CursorLockMode.Locked;
                            }

                            private void Update()
                            {
                                transform.Rotate(Vector3.up, Input.GetAxis("Mouse X") * sensitivity);
                                _pitch = Mathf.Clamp(_pitch - Input.GetAxis("Mouse Y") * sensitivity, -89f, 89f);
                                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);

                                Vector3 move = (transform.right * Input.GetAxisRaw("Horizontal") + transform.forward * Input.GetAxisRaw("Vertical")).normalized;
                                if (_cc.isGrounded && _verticalVel < 0f) _verticalVel = -2f;
                                _verticalVel += -19.62f * Time.deltaTime;

                                _cc.Move((move * moveSpeed + Vector3.up * _verticalVel) * Time.deltaTime);
                            }
                        }
                        """
                },
                new MechanicImplementation
                {
                    Engine = EngineKind.Godot,
                    Language = LanguageKind.GDScript,
                    EngineVersion = "Godot 4.3+",
                    FileName = "scripts/fps_controller.gd",
                    SceneHierarchyText = "Player (CharacterBody3D)\n├── CollisionShape3D\n└── Head (Node3D)\n    └── Camera3D",
                    ComponentDescriptionsJson = """[{"Name":"Head (Node3D)","Purpose":"Pivot for vertical pitch rotation."}]""",
                    SetupInstructions = "Capture mouse with Input.set_mouse_mode(Input.MOUSE_MODE_CAPTURED).",
                    CodeRaw = """
                        extends CharacterBody3D

                        @export var speed: float = 6.0
                        @export var sensitivity: float = 0.002
                        @onready var head: Node3D = $Head

                        func _ready() -> void:
                            Input.set_mouse_mode(Input.MOUSE_MODE_CAPTURED)

                        func _unhandled_input(event: InputEvent) -> void:
                            if event is InputEventMouseMotion:
                                rotate_y(-event.relative.x * sensitivity)
                                head.rotate_x(-event.relative.y * sensitivity)
                                head.rotation.x = clamp(head.rotation.x, deg_to_rad(-89.0), deg_to_rad(89.0))

                        func _physics_process(delta: float) -> void:
                            if not is_on_floor():
                                velocity.y -= 19.62 * delta
                            var input_dir := Input.get_vector("ui_left", "ui_right", "ui_up", "ui_down")
                            var dir := (transform.basis * Vector3(input_dir.x, 0, input_dir.y)).normalized()
                            velocity.x = dir.x * speed
                            velocity.z = dir.z * speed
                            move_and_slide()
                        """
                }
            ]
        },
        new()
        {
            Slug = "3d-third-person-movement",
            Title = "3D Third-Person Movement",
            Category = "Movement",
            Difficulty = DifficultyLevel.Intermediate,
            Description = "Camera-relative 3D character movement with smooth yaw alignment toward movement direction.",
            ExpectedResult = "Pressing 'Forward' always moves away from the orbit camera, while the character mesh smoothly turns to face its travel vector.",
            InputConfiguration = "WASD (move) + Mouse Orbit (camera spring arm).",
            ImplementationExplanation = "Compute target yaw from `atan2(input.x, input.z) + cameraYaw`, smoothly damp character rotation, and move along the rotated forward vector.",
            CommonMistakesJson = """["Rotating the player without decoupling the camera spring arm","Snapping rotation instantaneously instead of SmoothDampAngle / lerp_angle"]""",
            VariationsJson = """["Strafe lock-on mode","Root-motion driven locomotion"]""",
            OfficialReferencesJson = """[{"Title":"Unreal ACharacter","Url":"https://dev.epicgames.com/documentation/en-us/unreal-engine/API/Runtime/Engine/GameFramework/ACharacter","Source":"Epic Games"}]""",
            RelatedDemoSlug = null,
            RelatedBlueprintSlug = null,
            TagsCsv = "3d,third-person,orbit,camera-relative,unreal,unity",
            Implementations =
            [
                new MechanicImplementation
                {
                    Engine = EngineKind.Unreal,
                    Language = LanguageKind.Cpp,
                    EngineVersion = "UE 5.4+",
                    FileName = "GrailCharacter.cpp",
                    SceneHierarchyText = "AGrailCharacter\n├── CapsuleComponent\n├── Mesh (USkeletalMeshComponent)\n├── SpringArmComponent\n└── FollowCamera (UCameraComponent)",
                    ComponentDescriptionsJson = """[{"Name":"UCharacterMovementComponent","Purpose":"Built-in UE5 movement with bOrientRotationToMovement."}]""",
                    SetupInstructions = "Enable bOrientRotationToMovement = true on CharacterMovementComponent.",
                    CodeRaw = """
                        void AGrailCharacter::MoveForward(float Value)
                        {
                            if (Controller != nullptr && Value != 0.0f)
                            {
                                const FRotator YawRotation(0.f, Controller->GetControlRotation().Yaw, 0.f);
                                const FVector Direction = FRotationMatrix(YawRotation).GetUnitAxis(EAxis::X);
                                AddMovementInput(Direction, Value);
                            }
                        }
                        """
                },
                new MechanicImplementation
                {
                    Engine = EngineKind.Unity,
                    Language = LanguageKind.CSharp,
                    EngineVersion = "Unity 2022.3 LTS / Unity 6",
                    FileName = "Assets/Scripts/ThirdPersonMover.cs",
                    SceneHierarchyText = "Player (CharacterController)\n└── VisualMesh",
                    ComponentDescriptionsJson = """[{"Name":"CharacterController","Purpose":"Moves capsule along camera-relative forward vector."}]""",
                    SetupInstructions = "Assign Main Camera transform to cameraTransform.",
                    CodeRaw = """
                        Vector3 inputDir = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical")).normalized;
                        if (inputDir.sqrMagnitude >= 0.01f)
                        {
                            float targetAngle = Mathf.Atan2(inputDir.x, inputDir.z) * Mathf.Rad2Deg + cameraTransform.eulerAngles.y;
                            float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref _turnSmoothVelocity, 0.1f);
                            transform.rotation = Quaternion.Euler(0f, angle, 0f);
                            Vector3 moveDir = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;
                            _controller.Move(moveDir * moveSpeed * Time.deltaTime);
                        }
                        """
                }
            ]
        },
        new()
        {
            Slug = "jumping-and-double-jumping",
            Title = "Jumping and Double Jumping",
            Category = "Movement",
            Difficulty = DifficultyLevel.Beginner,
            Description = "Multi-jump air counter with variable jump height (short-hop on early button release) and asymmetric fall gravity.",
            ExpectedResult = "Tapping Jump gives a low hop; holding gives a full arc; pressing again mid-air consumes one air-jump charge.",
            InputConfiguration = "Jump pressed + Jump released.",
            ImplementationExplanation = "Reset `airJumpsRemaining = maxAirJumps` on ground contact. On jump release while rising (`velocity.y < 0` in 2D top-down coords), multiply vertical velocity by `0.5`.",
            CommonMistakesJson = """["Consuming air jump on the same frame as ground jump","Applying jump-cut when already falling"]""",
            VariationsJson = """["Wall jump reset","Resetting air jumps on enemy bounce / stomp"]""",
            OfficialReferencesJson = """[{"Title":"Game Feel - Jumping","Url":"https://docs.godotengine.org/en/stable/","Source":"Godot Docs"}]""",
            RelatedDemoSlug = "platformer-controller",
            RelatedBlueprintSlug = "godot-platformer-player",
            TagsCsv = "jump,double-jump,variable-jump,gravity,platformer",
            Implementations =
            [
                new MechanicImplementation
                {
                    Engine = EngineKind.Godot,
                    Language = LanguageKind.GDScript,
                    EngineVersion = "Godot 4.3+",
                    FileName = "scripts/double_jump.gd",
                    SceneHierarchyText = "Player (CharacterBody2D)",
                    ComponentDescriptionsJson = """[{"Name":"CharacterBody2D","Purpose":"Tracks is_on_floor() and _air_jumps."}]""",
                    SetupInstructions = "Ensure 'jump' action is mapped in Input Map.",
                    CodeRaw = """
                        @export var max_air_jumps: int = 1
                        @export var jump_velocity: float = -440.0
                        var _air_jumps: int = 0

                        func _physics_process(delta: float) -> void:
                            if is_on_floor():
                                _air_jumps = max_air_jumps
                            else:
                                var grav_mult := 1.5 if velocity.y > 0.0 else 1.0
                                velocity += get_gravity() * grav_mult * delta

                            if Input.is_action_just_pressed("jump"):
                                if is_on_floor():
                                    velocity.y = jump_velocity
                                elif _air_jumps > 0:
                                    _air_jumps -= 1
                                    velocity.y = jump_velocity * 0.9

                            if Input.is_action_just_released("jump") and velocity.y < 0.0:
                                velocity.y *= 0.5
                            move_and_slide()
                        """
                }
            ]
        },
        new()
        {
            Slug = "dash-and-sprint",
            Title = "Dash and Sprint",
            Category = "Movement",
            Difficulty = DifficultyLevel.Intermediate,
            Description = "Cooldown-gated burst dash (temporarily overriding gravity) paired with stamina/speed sprint.",
            ExpectedResult = "Pressing Dash launches the player in their facing/input direction for ~0.15s with crisp recovery and cooldown.",
            InputConfiguration = "Shift (Sprint hold) + K / Right-Click / Gamepad East (Dash).",
            ImplementationExplanation = "Maintain `dashTimer` and `cooldownTimer`. While `dashTimer > 0`, lock velocity to `dashDir * dashSpeed` and skip gravity.",
            CommonMistakesJson = """["Allowing infinite dash spam without cooldown","Dashing into walls without collision sliding"]""",
            VariationsJson = """["Invulnerability frames (i-frames) during dash","Air-dash reset on floor touch"]""",
            OfficialReferencesJson = """[]""",
            RelatedDemoSlug = "top-down-movement",
            RelatedBlueprintSlug = null,
            TagsCsv = "dash,sprint,movement,cooldown,iframes",
            Implementations =
            [
                new MechanicImplementation
                {
                    Engine = EngineKind.Unity,
                    Language = LanguageKind.CSharp,
                    EngineVersion = "Unity 2022.3 LTS / Unity 6",
                    FileName = "Assets/Scripts/DashController.cs",
                    SceneHierarchyText = "Player (Rigidbody2D)",
                    ComponentDescriptionsJson = """[{"Name":"Rigidbody2D","Purpose":"Stores original gravityScale during dash."}]""",
                    SetupInstructions = "Attach to Player with Rigidbody2D.",
                    CodeRaw = """
                        public IEnumerator PerformDash(Vector2 dir)
                        {
                            _isDashing = true;
                            _canDash = false;
                            float prevGravity = _rb.gravityScale;
                            _rb.gravityScale = 0f;
                            _rb.linearVelocity = dir.normalized * dashSpeed;
                            yield return new WaitForSeconds(dashDuration);
                            _rb.gravityScale = prevGravity;
                            _isDashing = false;
                            yield return new WaitForSeconds(dashCooldown);
                            _canDash = true;
                        }
                        """
                }
            ]
        },
        new()
        {
            Slug = "finite-state-machine",
            Title = "Finite State Machine (FSM)",
            Category = "Architecture",
            Difficulty = DifficultyLevel.Intermediate,
            Description = "Cleanly separates Idle, Run, Jump, Fall, and Attack behaviors into isolated State objects with Enter/Update/Exit hooks.",
            ExpectedResult = "Zero tangled boolean flags (`isJumping && !isAttacking && ...`); each state owns its own transitions and animations.",
            InputConfiguration = "Driven by player input events and physics flags.",
            ImplementationExplanation = "Define an `IState` interface (or Godot `State` node class) with `Enter()`, `Update(dt)`, and `Exit()`. A `StateMachine` coordinator holds `CurrentState` and executes `TransitionTo(next)`.",
            CommonMistakesJson = """["Forgetting to call Exit() on the old state before Enter() on the new state","Transitioning to the same state every frame"]""",
            VariationsJson = """["Hierarchical State Machine (HFSM)","Pushdown Automata (pause/menu stack)"]""",
            OfficialReferencesJson = """[{"Title":"Game Programming Patterns - State","Url":"https://gameprogrammingpatterns.com/state.html","Source":"Robert Nystrom"}]""",
            RelatedDemoSlug = "finite-state-machine",
            RelatedBlueprintSlug = "godot-platformer-player",
            TagsCsv = "fsm,state-machine,architecture,patterns,csharp,gdscript",
            Implementations =
            [
                new MechanicImplementation
                {
                    Engine = EngineKind.Godot,
                    Language = LanguageKind.GDScript,
                    EngineVersion = "Godot 4.3+",
                    FileName = "scripts/state_machine.gd",
                    SceneHierarchyText = "Player\n└── StateMachine (Node)\n    ├── Idle\n    ├── Run\n    ├── Jump\n    └── Fall",
                    ComponentDescriptionsJson = """[{"Name":"StateMachine","Purpose":"Node holding child State nodes and delegating _physics_process."}]""",
                    SetupInstructions = "Add child State nodes under StateMachine and assign initial_state.",
                    CodeRaw = """
                        extends Node
                        @export var initial_state: Node
                        var current_state: Node

                        func _ready() -> void:
                            if initial_state:
                                transition_to(initial_state)

                        func transition_to(next_state: Node) -> void:
                            if current_state == next_state:
                                return
                            if current_state and current_state.has_method("exit"):
                                current_state.exit()
                            current_state = next_state
                            if current_state.has_method("enter"):
                                current_state.enter()
                        """
                },
                new MechanicImplementation
                {
                    Engine = EngineKind.Unity,
                    Language = LanguageKind.CSharp,
                    EngineVersion = "Unity 2022.3 LTS / Unity 6",
                    FileName = "Assets/Scripts/StateMachine.cs",
                    SceneHierarchyText = "Player (MonoBehaviour) -> StateMachine (POCO)",
                    ComponentDescriptionsJson = """[{"Name":"StateMachine","Purpose":"Plain C# class; zero MonoBehaviour overhead per state."}]""",
                    SetupInstructions = "Instantiate in Awake() and call Update(Time.deltaTime).",
                    CodeRaw = """
                        public interface IState
                        {
                            void Enter();
                            void Update(float dt);
                            void Exit();
                        }

                        public sealed class StateMachine
                        {
                            public IState? Current { get; private set; }
                            public void ChangeState(IState next)
                            {
                                if (ReferenceEquals(Current, next)) return;
                                Current?.Exit();
                                Current = next;
                                Current.Enter();
                            }
                        }
                        """
                }
            ]
        },
        new()
        {
            Slug = "health-and-damage",
            Title = "Health and Damage System",
            Category = "Combat",
            Difficulty = DifficultyLevel.Beginner,
            Description = "Decoupled `IDamageable` / `HealthComponent` with invulnerability frames (i-frames), hit events, and death signaling.",
            ExpectedResult = "UI health bars and audio react via events without weapons or enemies coupling to specific Player classes.",
            InputConfiguration = "Triggered by Hitbox/Hurtbox overlap or projectile impact.",
            ImplementationExplanation = "Encapsulate `CurrentHealth`, `MaxHealth`, and `InvulnerableTimer` in a reusable component. Emit `OnDamaged` and `OnDied` events.",
            CommonMistakesJson = """["Triggering OnDied multiple times when hit twice in one frame","Hardcoding FindObjectOfType<HUD>() inside TakeDamage()"]""",
            VariationsJson = """["Shield/armor absorption layer","Damage-over-time (DoT) status ticks"]""",
            OfficialReferencesJson = """[]""",
            RelatedDemoSlug = "collision-detection",
            RelatedBlueprintSlug = null,
            TagsCsv = "health,damage,combat,iframes,events",
            Implementations =
            [
                new MechanicImplementation
                {
                    Engine = EngineKind.Unity,
                    Language = LanguageKind.CSharp,
                    EngineVersion = "Unity 2022.3 LTS / Unity 6",
                    FileName = "Assets/Scripts/HealthComponent.cs",
                    SceneHierarchyText = "Entity -> HealthComponent + Hurtbox (Collider2D)",
                    ComponentDescriptionsJson = """[{"Name":"HealthComponent","Purpose":"Manages HP, i-frames, and C# events."}]""",
                    SetupInstructions = "Attach to any Player, Enemy, or Destructible prop.",
                    CodeRaw = """
                        public interface IDamageable { void TakeDamage(float amount); }

                        public class HealthComponent : MonoBehaviour, IDamageable
                        {
                            [SerializeField] private float maxHealth = 100f;
                            [SerializeField] private float iFrameDuration = 0.4f;
                            private float _current;
                            private float _iFrameTimer;
                            private bool _isDead;

                            public event Action<float, float>? OnHealthChanged;
                            public event Action? OnDied;

                            private void Awake() => _current = maxHealth;
                            private void Update() => _iFrameTimer = Mathf.Max(0f, _iFrameTimer - Time.deltaTime);

                            public void TakeDamage(float amount)
                            {
                                if (_isDead || _iFrameTimer > 0f || amount <= 0f) return;
                                _current = Mathf.Max(0f, _current - amount);
                                _iFrameTimer = iFrameDuration;
                                OnHealthChanged?.Invoke(_current, maxHealth);
                                if (_current <= 0f) { _isDead = true; OnDied?.Invoke(); }
                            }
                        }
                        """
                }
            ]
        },
        new()
        {
            Slug = "projectile-system",
            Title = "Projectile System (Pooled)",
            Category = "Combat",
            Difficulty = DifficultyLevel.Intermediate,
            Description = "Object-pooled projectile spawning with lifetime expiry, layer-filtered impact, and swept collision.",
            ExpectedResult = "Rapid-fire weapons spawn hundreds of projectiles with zero GC allocation spikes and no wall tunneling.",
            InputConfiguration = "Fire action (Left Mouse / J / Gamepad Trigger).",
            ImplementationExplanation = "Rent a projectile from an `ObjectPool<T>`, initialize position/velocity/lifetime, and return it to the pool on hit or expiry.",
            CommonMistakesJson = """["Calling Instantiate() and Destroy() on every bullet","Bullets colliding with the shooter's own collider"]""",
            VariationsJson = """["Homing missiles (steering toward target)","Piercing / ricochet projectiles"]""",
            OfficialReferencesJson = """[{"Title":"Unity ObjectPool<T>","Url":"https://docs.unity3d.com/ScriptReference/Pool.ObjectPool_1.html","Source":"Unity Docs"}]""",
            RelatedDemoSlug = "collision-detection",
            RelatedBlueprintSlug = null,
            TagsCsv = "projectile,bullets,object-pool,combat,collision",
            Implementations =
            [
                new MechanicImplementation
                {
                    Engine = EngineKind.Unity,
                    Language = LanguageKind.CSharp,
                    EngineVersion = "Unity 2022.3 LTS / Unity 6",
                    FileName = "Assets/Scripts/Projectile.cs",
                    SceneHierarchyText = "ProjectilePool -> Projectile (Collider2D, IsTrigger = true)",
                    ComponentDescriptionsJson = """[{"Name":"Projectile","Purpose":"Moves linearly and returns to pool on lifetime <= 0 or trigger hit."}]""",
                    SetupInstructions = "Put Shooter and Projectile on separate collision layers in Physics 2D matrix.",
                    CodeRaw = """
                        public class Projectile : MonoBehaviour
                        {
                            private Vector2 _velocity;
                            private float _lifeRemaining;
                            private Action<Projectile>? _release;

                            public void Launch(Vector2 dir, float speed, float lifetime, Action<Projectile> release)
                            {
                                _velocity = dir.normalized * speed;
                                _lifeRemaining = lifetime;
                                _release = release;
                            }

                            private void Update()
                            {
                                transform.position += (Vector3)(_velocity * Time.deltaTime);
                                _lifeRemaining -= Time.deltaTime;
                                if (_lifeRemaining <= 0f) _release?.Invoke(this);
                            }
                        }
                        """
                }
            ]
        },
        new()
        {
            Slug = "enemy-patrol-and-chase",
            Title = "Enemy Patrol and Chase AI",
            Category = "AI",
            Difficulty = DifficultyLevel.Intermediate,
            Description = "Waypoint-patrolling enemy that transitions to Chase on aggro detection and returns to Patrol when target escapes.",
            ExpectedResult = "Enemies smoothly walk between patrol points, detect the player within aggro radius, and disengage cleanly.",
            InputConfiguration = "Autonomous AI driven by distance/line-of-sight checks.",
            ImplementationExplanation = "Combine a 2-state FSM (`Patrol`, `Chase`) with hysteresis (`aggroRadius < leashRadius`) so the enemy doesn't flicker rapidly at the detection boundary.",
            CommonMistakesJson = """["Using identical aggro and leash radius (causes rapid state flickering)","Forgetting line-of-sight raycast (seeing through walls)"]""",
            VariationsJson = """["A* grid pathfinding around obstacles","Alert / Investigate last known position state"]""",
            OfficialReferencesJson = """[]""",
            RelatedDemoSlug = "camera-follow",
            RelatedBlueprintSlug = "godot-enemy-ai",
            TagsCsv = "ai,enemy,patrol,chase,fsm,aggro",
            Implementations =
            [
                new MechanicImplementation
                {
                    Engine = EngineKind.Godot,
                    Language = LanguageKind.GDScript,
                    EngineVersion = "Godot 4.3+",
                    FileName = "scripts/enemy_patrol_chase.gd",
                    SceneHierarchyText = "Enemy (CharacterBody2D)\n├── Sprite2D\n├── CollisionShape2D\n└── DetectionZone (Area2D)",
                    ComponentDescriptionsJson = """[{"Name":"DetectionZone (Area2D)","Purpose":"Emits body_entered / body_exited for aggro."}]""",
                    SetupInstructions = "Assign patrol_points array in Inspector.",
                    CodeRaw = """
                        extends CharacterBody2D

                        enum AIState { PATROL, CHASE }
                        @export var speed: float = 130.0
                        @export var patrol_points: Array[Vector2] = []
                        var state: AIState = AIState.PATROL
                        var target: Node2D = null
                        var _wp_index: int = 0

                        func _physics_process(_delta: float) -> void:
                            if state == AIState.CHASE and is_instance_valid(target):
                                velocity = (target.global_position - global_position).normalized() * speed * 1.35
                            elif patrol_points.size() > 0:
                                var dest := patrol_points[_wp_index]
                                if global_position.distance_to(dest) < 8.0:
                                    _wp_index = (_wp_index + 1) % patrol_points.size()
                                velocity = (dest - global_position).normalized() * speed
                            move_and_slide()
                        """
                }
            ]
        }
    ];
}
