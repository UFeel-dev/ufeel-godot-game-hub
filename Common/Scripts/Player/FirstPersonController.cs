using Godot;

namespace GameHub.Common
{
    public partial class FirstPersonController : CharacterBody3D
    {
        private const float MaxPitch = 89f;
        private const float MouseScale = 0.1f;

        [Export] private float moveSpeed = 5f;
        [Export] private float gravity = -9.81f;
        [Export] private Node3D cameraRoot = null!;
        [Export] private float mouseSensitivity = 2f;

        private Footsteps footsteps = null!;
        private SpotLight3D? flashlight;
        private float flashlightIntensity;
        private float pitch;
        private float verticalVelocity;
        private bool isMouseLookEnabled = true;

        public override void _Ready()
        {
            footsteps = new Footsteps(this);
            flashlight = cameraRoot.GetNodeOrNull<SpotLight3D>("FlashLight");
            if (flashlight != null)
                flashlightIntensity = flashlight.LightEnergy;

            SetCursorLocked(true);
        }

        public override void _Process(double delta)
        {
            if (UiFocus.IsCaptured)
                return;

            UpdateFlashlight();
            if (isMouseLookEnabled && GetWindow().HasFocus() && Input.MouseMode != Input.MouseModeEnum.Captured)
                SetCursorLocked(true);

            if (isMouseLookEnabled)
            {
                Move((float)delta);
                Look();
            }

            if (KeyBinds.Down(KeyAction.FreeMouse))
            {
                isMouseLookEnabled = !isMouseLookEnabled;
                SetCursorLocked(isMouseLookEnabled);
            }
        }

        public void Teleport(Vector3 position)
        {
            GlobalPosition = position;
            footsteps.Reset(position);
        }

        private static void SetCursorLocked(bool locked)
        {
            Input.MouseMode = locked ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
        }

        private void UpdateFlashlight()
        {
            if (flashlight == null)
                return;

            if (KeyBinds.Down(KeyAction.Flashlight))
                flashlight.Visible = !flashlight.Visible;

            flashlight.LightEnergy = flashlightIntensity * GameSettings.FlashlightMultiplier;
        }

        private void Move(float deltaTime)
        {
            Vector3 move = (GlobalBasis.X * KeyBinds.HorizontalAxis()) - (GlobalBasis.Z * KeyBinds.VerticalAxis());
            verticalVelocity += gravity * deltaTime;
            move.Y = verticalVelocity;

            Velocity = moveSpeed * move;
            MoveAndSlide();
            if (IsOnFloor())
                verticalVelocity = gravity * deltaTime;
            footsteps.Tick(GlobalPosition, IsOnFloor());
        }

        private void Look()
        {
            Vector2 mouse = FrameInput.MouseDelta * MouseScale;
            Vector2 delta = new Vector2(mouse.X, -mouse.Y) * (mouseSensitivity * GameSettings.LookMultiplier);

            pitch = Mathf.Clamp(pitch - delta.Y, -MaxPitch, MaxPitch);
            cameraRoot.RotationDegrees = new Vector3(-pitch, 0f, 0f);
            RotateY(-Mathf.DegToRad(delta.X));
        }
    }
}
