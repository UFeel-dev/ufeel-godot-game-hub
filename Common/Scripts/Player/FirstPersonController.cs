using Godot;

namespace GameHub.Common
{
    public partial class FirstPersonController : CharacterBody3D
    {
        private const float MaxPitch = 89f;
        private const float MouseScale = 0.07f;
        private const float PadLookDegreesPerSecond = 70f;
        private const float TurnRate = 4f;
        private const float StepHeight = 0.3f;
        private const float StepProbe = 0.05f;
        private const float StepClearance = 0.01f;

        [Export] private float moveSpeed = 5f;
        [Export] private float gravity = -9.81f;
        [Export(PropertyHint.Range, "0,5,0.05,or_greater")] private float jumpHeight;
        [Export] private Node3D cameraRoot = null!;
        [Export] private float mouseSensitivity = 2f;

        private Footsteps footsteps = null!;
        private float footOffset;
        private float footRadius;
        private Camera3D? camera;
        private SpotLight3D? flashlight;
        private float flashlightIntensity;
        private float pitch;
        private float verticalVelocity;
        private bool isMouseLookEnabled = true;

        public override void _Ready()
        {
            footsteps = new Footsteps(this);
            FloorSnapLength = StepHeight;
            CapsuleShape3D capsule = (CapsuleShape3D)GetNode<CollisionShape3D>("Collision").Shape;
            footOffset = capsule.Height / 2f;
            footRadius = capsule.Radius;
            camera = cameraRoot.GetNodeOrNull<Camera3D>("Camera");
            flashlight = cameraRoot.GetNodeOrNull<SpotLight3D>("FlashLight");
            if (flashlight != null)
                flashlightIntensity = flashlight.LightEnergy;
        }

        public override void _Process(double delta)
        {
            if (camera != null)
                camera.Fov = GameSettings.FieldOfView;

            if (UiFocus.IsCaptured)
                return;

            UpdateFlashlight();
            bool mouseCaptured = CursorState.Current == Input.MouseModeEnum.Captured;
            if (isMouseLookEnabled && (GetWindow().HasFocus() || AutomatedRun.IsOn) && !mouseCaptured)
                SetCursorLocked(true);

            if (isMouseLookEnabled || Heading != null)
            {
                Move((float)delta);
                if (Heading is { } heading)
                    Face(heading, (float)delta);
                else
                    Look((float)delta, mouseCaptured);
            }

            if (KeyBinds.Down(KeyAction.FreeMouse))
            {
                isMouseLookEnabled = !isMouseLookEnabled;
                SetCursorLocked(isMouseLookEnabled);
            }
        }

        public Vector3? Heading { get; set; }

        public float FootHeight => GlobalPosition.Y - footOffset;

        public SpotLight3D? Flashlight => flashlight;

        public void Teleport(Vector3 position)
        {
            GlobalPosition = position;
            footsteps.Reset(position);
        }

        public void LookAhead()
        {
            pitch = 0f;
            cameraRoot.Rotation = Vector3.Zero;
            Rotation = Vector3.Zero;
        }

        private static void SetCursorLocked(bool locked)
        {
            CursorState.Current = locked ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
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
            Vector3 move = Heading ?? ((GlobalBasis.X * KeyBinds.HorizontalAxis()) - (GlobalBasis.Z * KeyBinds.VerticalAxis()));
            verticalVelocity += gravity * deltaTime;
            if (jumpHeight > 0f && IsOnFloor() && KeyBinds.Down(KeyAction.Jump))
                verticalVelocity = Mathf.Sqrt(2f * -gravity * jumpHeight / moveSpeed);
            move.Y = verticalVelocity;

            Velocity = moveSpeed * move;
            if (IsOnFloor())
                StepUp(new Vector3(Velocity.X, 0f, Velocity.Z) * deltaTime);
            MoveAndSlide();
            if (IsOnFloor())
                verticalVelocity = gravity * deltaTime;
            footsteps.Tick(GlobalPosition, IsOnFloor());
        }

        private void StepUp(Vector3 motion)
        {
            Transform3D start = GlobalTransform;
            if (motion == Vector3.Zero || !TestMove(start, motion))
                return;

            float feet = GlobalPosition.Y - footOffset;
            Vector3 probe = GlobalPosition + (motion.Normalized() * (footRadius + StepProbe));
            using PhysicsRayQueryParameters3D query = PhysicsRayQueryParameters3D.Create(
                new Vector3(probe.X, feet + StepHeight, probe.Z), new Vector3(probe.X, feet, probe.Z), CollisionMask, new Godot.Collections.Array<Rid> { GetRid() });
            using Godot.Collections.Dictionary hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
            if (hit.Count == 0)
                return;

            float rise = ((Vector3)hit["position"]).Y - feet + StepClearance;
            if (rise <= StepClearance * 2f || TestMove(start, Vector3.Up * rise) || TestMove(start.Translated(Vector3.Up * rise), motion))
                return;

            GlobalPosition += Vector3.Up * rise;
        }

        private void Face(Vector3 heading, float deltaTime)
        {
            float blend = 1f - Mathf.Exp(-TurnRate * deltaTime);
            pitch = Mathf.Lerp(pitch, 0f, blend);
            cameraRoot.RotationDegrees = new Vector3(-pitch, 0f, 0f);
            if (heading != Vector3.Zero)
                Rotation = new Vector3(0f, Mathf.LerpAngle(Rotation.Y, Mathf.Atan2(-heading.X, -heading.Z), blend), 0f);
        }

        private void Look(float deltaTime, bool mouseCaptured)
        {
            Vector2 mouseDelta = mouseCaptured ? FrameInput.MouseDelta : Vector2.Zero;
            Vector2 mouse = (mouseDelta * MouseScale) + (new Vector2(PadInput.Look.X, -PadInput.Look.Y) * (PadLookDegreesPerSecond * deltaTime));
            Vector2 delta = new Vector2(mouse.X, GameSettings.InvertLook ? mouse.Y : -mouse.Y) * (mouseSensitivity * GameSettings.LookMultiplier);

            pitch = Mathf.Clamp(pitch - delta.Y, -MaxPitch, MaxPitch);
            cameraRoot.RotationDegrees = new Vector3(-pitch, 0f, 0f);
            RotateY(-Mathf.DegToRad(delta.X));
        }
    }
}
