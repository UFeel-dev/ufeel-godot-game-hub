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

        [Export] private float moveSpeed = 240f;
        [Export] private Camera2D camera = null!;
        [Export] private Node2D facingMarker = null!;

        public Vector2 LookDirection { get; private set; } = Vector2.Right;
        public (float X, float Y)? GazePoint { get; private set; }
        public bool IsMouseControl { get; private set; }

        private SurvivorGameManager? manager;
        private Vector2 gazeDirection;

        public override void _EnterTree()
        {
            AddToGroup(PlayerGroup);
        }

        public override void _Ready()
        {
            manager = GetTree().GetFirstNodeInGroup(SurvivorGameManager.ManagerGroup) as SurvivorGameManager;
            if (!float.IsFinite(moveSpeed) || moveSpeed <= 0f ||
                camera == null || facingMarker == null || manager == null)
            {
                GD.PushError($"{nameof(SurvivorPlayerController)} needs a game manager, finite positive movement speed, camera, and facing marker.");
                SetPhysicsProcess(false);
                SetProcess(false);
                return;
            }

            camera.Offset = Vector2.Zero;
            camera.MakeCurrent();
        }

        public override void _ExitTree()
        {
            PointerInput.ShowCursor(false);
        }

        public override void _Process(double delta)
        {
            if (manager?.IsPlaying == true && KeyBinds.Down(KeyAction.FreeMouse))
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
                return;
            }

            Vector2 movement = IsMouseControl
                ? GetMouseMovement()
                : GazePoint.HasValue
                    ? ApplyDeadZone(gazeDirection)
                    : new Vector2(KeyBinds.HorizontalAxis(), -KeyBinds.VerticalAxis());
            if (movement.LengthSquared() > 1f)
                movement = movement.Normalized();

            if (movement.LengthSquared() > 0f)
                SetLookDirection(movement);

            Velocity = movement * moveSpeed;
            MoveAndSlide();
        }

        public void ResetForRun(Vector2 position)
        {
            GlobalPosition = position;
            Velocity = Vector2.Zero;
            camera.Offset = Vector2.Zero;
            PointerInput.ShowCursor(IsMouseControl);
            SetLookDirection(Vector2.Right);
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
    }
}
