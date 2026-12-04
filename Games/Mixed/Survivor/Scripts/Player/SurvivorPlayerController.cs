using System;
using GameHub.Common;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    public partial class SurvivorPlayerController : CharacterBody2D
    {
        public const string PlayerGroup = "SurvivorPlayer";

        private const float GazeDeadZone = 0.1f;
        private const float MouseStopDistance = 16f;
        private const float ArenaMargin = 64f;
        private const float HasteAfterimageInterval = 0.07f;

        private static readonly Color HasteAfterimageColor = new(1f, 0.9f, 0.35f, 0.5f);
        private const float ShakeDecay = 2.5f;
        private const float MaximumShakeOffset = 18f;

        private static readonly Color HitFlashTint = new(1f, 0.52f, 0.48f);
        private static readonly Color InvulnerableTint = new(1f, 1f, 1f, 0.45f);

        [Export] private float moveSpeed = 240f;
        [Export] private Camera2D camera = null!;
        [Export] private Node2D facingMarker = null!;
        [Export] private CanvasItem shieldVisual = null!;

        public Vector2 LookDirection { get; private set; } = Vector2.Right;
        public (float X, float Y)? GazePoint { get; private set; }
        public bool IsMouseControl { get; private set; }

        public float MovementSpeed => moveSpeed * (manager?.Stats.MoveSpeedMultiplier ?? 1f) * Buffs.MoveSpeedMultiplier;

        public SurvivorPlayerBuffs Buffs { get; } = new();

        public bool IsMovementOverridden { get; private set; }

        /// <summary>Gets the world point the player aims at with the mouse or the gaze, if any.</summary>
        public Vector2? AimPoint
        {
            get
            {
                if (IsMouseControl)
                    return GetGlobalMousePosition();

                if (GazePoint is not { } gaze)
                    return null;

                Vector2 screenPoint = GetViewportRect().Size * new Vector2(gaze.X, gaze.Y);
                return GetCanvasTransform().AffineInverse() * screenPoint;
            }
        }

        private Vector2 knockbackVelocity;
        private float hitFlashRemaining;
        private float hasteAfterimageTimer;
        private float shake;
        private SurvivorGameManager? manager;
        private Vector2 gazeDirection;

        public static SurvivorPlayerController? Current { get; private set; }

        public Vector2? SimulatedMovement { get; set; }

        public override void _EnterTree()
        {
            AddToGroup(PlayerGroup);
            Current = this;
        }

        public override void _Ready()
        {
            manager = GetTree().GetFirstNodeInGroup(SurvivorGameManager.ManagerGroup) as SurvivorGameManager;
            if (!SurvivorValidation.IsPositive(moveSpeed) ||
                camera == null || facingMarker == null || shieldVisual == null || manager == null)
            {
                GD.PushError($"{nameof(SurvivorPlayerController)} needs a game manager, finite positive movement speed, camera, facing marker, and shield visual.");
                SetPhysicsProcess(false);
                SetProcess(false);
                return;
            }

            camera.Offset = Vector2.Zero;
            camera.MakeCurrent();
            Modulate = Colors.White;
        }

        public override void _ExitTree()
        {
            PointerInput.ShowCursor(false);
            if (Current == this)
                Current = null;
        }

        public override void _Process(double delta)
        {
            if (manager?.IsPlaying != true)
            {
                GazePoint = null;
                gazeDirection = Vector2.Zero;
                return;
            }

            if (KeyBinds.Down(KeyAction.FreeMouse))
                SetMouseControl(!IsMouseControl);

            EyeTrackingResult eyeTracking = UFeelAPI.EyeTracking.Current;
            if (eyeTracking.IsTracked && !eyeTracking.AreEyesClosed &&
                float.IsFinite(eyeTracking.GazeX) && float.IsFinite(eyeTracking.GazeY))
            {
                GazePoint = (Mathf.Clamp(eyeTracking.GazeX, 0f, 1f), Mathf.Clamp(eyeTracking.GazeY, 0f, 1f));
                gazeDirection = new Vector2((GazePoint.Value.X * 2f) - 1f, (GazePoint.Value.Y * 2f) - 1f);
                Vector2 responsiveGaze = ApplyDeadZone(gazeDirection);
                if (!IsMouseControl && responsiveGaze.LengthSquared() > 0f)
                    SetLookDirection(responsiveGaze);
                return;
            }

            GazePoint = null;
            gazeDirection = Vector2.Zero;
        }

        public override void _PhysicsProcess(double delta)
        {
            if (manager?.IsPlaying != true)
            {
                Velocity = Vector2.Zero;
                knockbackVelocity = Vector2.Zero;
                camera.Offset = Vector2.Zero;
                return;
            }

            float deltaTime = (float)delta;
            UpdateShake(deltaTime);
            Buffs.Tick(deltaTime);
            hitFlashRemaining = Mathf.Max(0f, hitFlashRemaining - deltaTime);
            Modulate = CurrentTint();
            shieldVisual.Visible = Buffs.Shield > 0;
            if (IsMovementOverridden)
                return;

            Vector2 movement = new(KeyBinds.HorizontalAxis(), -KeyBinds.VerticalAxis());
            if (SimulatedMovement is Vector2 simulated)
                movement = simulated;
            else if (IsMouseControl)
                movement = GetMouseMovement();
            else if (GazePoint.HasValue)
                movement = ApplyDeadZone(gazeDirection);
            if (movement.LengthSquared() > 1f)
                movement = movement.Normalized();

            if (movement.LengthSquared() > 0f)
                SetLookDirection(movement);

            Velocity = (movement * MovementSpeed) + knockbackVelocity;
            MoveAndSlide();
            knockbackVelocity = knockbackVelocity.MoveToward(Vector2.Zero, 1050f * deltaTime);
            LeaveHasteAfterimage(deltaTime, movement);
        }

        public void ResetForRun(Vector2 position)
        {
            knockbackVelocity = Vector2.Zero;
            hitFlashRemaining = 0f;
            shake = 0f;
            Buffs.Reset();
            IsMovementOverridden = false;
            shieldVisual.Visible = false;
            GlobalPosition = position;
            Velocity = Vector2.Zero;
            camera.Offset = Vector2.Zero;
            PointerInput.ShowCursor(IsMouseControl);
            SetLookDirection(Vector2.Right);
            Modulate = Colors.White;
        }

        public void ApplyHitKnockback(Vector2 direction)
        {
            if (!float.IsFinite(direction.X) || !float.IsFinite(direction.Y))
                throw new ArgumentException("Knockback direction must be finite.", nameof(direction));

            Vector2 impulseDirection = direction.LengthSquared() > 0f ? direction.Normalized() : LookDirection;
            knockbackVelocity = (impulseDirection * 340f) + (knockbackVelocity * 0.2f);
            hitFlashRemaining = 0.18f;
        }

        public bool TryBeginMovementOverride()
        {
            if (IsMovementOverridden)
                return false;

            IsMovementOverridden = true;
            return true;
        }

        public void MoveOverridden(Vector2 velocity)
        {
            Velocity = velocity;
            MoveAndSlide();
        }

        public void EndMovementOverride()
        {
            IsMovementOverridden = false;
        }

        public void Teleport(Vector2 destination)
        {
            GlobalPosition = SurvivorArena.ClampInside(destination, ArenaMargin);
            Velocity = Vector2.Zero;
        }

        public void Shake(float strength)
        {
            shake = Mathf.Max(shake, Mathf.Clamp(strength, 0f, 1f));
        }

        private void UpdateShake(float deltaTime)
        {
            if (deltaTime <= 0f)
                return;

            shake = Mathf.Max(0f, shake - (ShakeDecay * deltaTime));
            float offset = shake * shake * MaximumShakeOffset;
            camera.Offset = offset > 0f
                ? new Vector2((float)GD.RandRange(-1f, 1f), (float)GD.RandRange(-1f, 1f)) * offset
                : Vector2.Zero;
        }

        private Vector2 GetMouseMovement()
        {
            Vector2 towardMouse = GetGlobalMousePosition() - GlobalPosition;
            return towardMouse.LengthSquared() <= MouseStopDistance * MouseStopDistance
                ? Vector2.Zero
                : towardMouse.Normalized();
        }

        private void SetMouseControl(bool enabled)
        {
            IsMouseControl = enabled;
            PointerInput.ShowCursor(enabled);
        }

        private static Vector2 ApplyDeadZone(Vector2 direction)
        {
            float magnitude = Mathf.Clamp(direction.Length(), 0f, 1f);
            if (magnitude <= GazeDeadZone)
                return Vector2.Zero;

            float response = (magnitude - GazeDeadZone) / (1f - GazeDeadZone);
            return direction.Normalized() * response;
        }

        private void SetLookDirection(Vector2 direction)
        {
            if (direction.LengthSquared() <= 0f)
                return;

            LookDirection = direction.Normalized();
            facingMarker.Rotation = LookDirection.Angle();
        }

        private Color CurrentTint()
        {
            if (hitFlashRemaining > 0f)
                return HitFlashTint;

            return Buffs.IsInvulnerable ? InvulnerableTint : Colors.White;
        }

        private void LeaveHasteAfterimage(float deltaTime, Vector2 movement)
        {
            hasteAfterimageTimer -= deltaTime;
            if (Buffs.MoveSpeedMultiplier <= 1f || movement.LengthSquared() <= 0f || hasteAfterimageTimer > 0f)
                return;

            hasteAfterimageTimer = HasteAfterimageInterval;
            SurvivorAfterimage.Spawn(GetParent(), GlobalPosition, HasteAfterimageColor);
        }
    }
}
