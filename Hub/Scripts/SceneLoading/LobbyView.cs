using Godot;
using Environment = Godot.Environment;

namespace GameHub.Hub
{
    public sealed partial class LobbyView : SubViewport
    {
        private const float DoorHeight = 2.1f;
        private const float Reach = 2f;
        private const float CloseDistance = 1.2f;
        private const float MinDistance = 0.05f;
        private const float ViewDistance = 300f;
        private const float Brightness = 1.7f;

        private static readonly Transform3D Entrance = new(
            new Basis(Vector3.Up, Mathf.Pi),
            new Vector3(0f, HubLayout.DoorSill + (DoorHeight * Reach / 2f), HubLayout.EntryZ + 1.6f));

        private readonly Camera3D camera = null!;
        private readonly ShaderMaterial material = null!;

        public LobbyView()
        {
        }

        public LobbyView(MeshInstance3D screen, ShaderMaterial portalScreen, uint hubLayer, Environment? environment)
        {
            Screen = screen;
            Name = nameof(LobbyView);
            ProcessPriority = 1000;
            UseDebanding = true;
            RenderTargetUpdateMode = UpdateMode.Always;
            camera = new Camera3D { Current = true, CullMask = hubLayer, Environment = environment };
            AddChild(camera);
            material = (ShaderMaterial)portalScreen.Duplicate();
        }

        public MeshInstance3D? Screen { get; }

        public override void _Ready()
        {
            material.SetShaderParameter("view", GetTexture());
            material.SetShaderParameter("brightness", Brightness);
            Follow();
            if (IsInstanceValid(Screen))
                Screen!.MaterialOverride = material;
        }

        public override void _Process(double delta) => Follow();

        private void Follow()
        {
            if (!IsInstanceValid(Screen) || Screen!.GetViewport().GetCamera3D() is not { } viewer)
                return;

            Vector3 eye = Screen.GlobalTransform.AffineInverse() * viewer.GlobalPosition * new Vector3(Reach, DoorHeight * Reach, Reach);
            Vector2I window = DisplayServer.WindowGetSize().Max(Vector2I.One);
            bool close = eye.Z < CloseDistance;
            Vector2I size = close ? window : new Vector2I(Mathf.CeilToInt(window.Y / DoorHeight), window.Y);
            if (Size != size)
                Size = size;

            material.SetShaderParameter("screen_space", close);
            float distance = Mathf.Max(eye.Z, MinDistance);
            if (close)
            {
                Basis turn = Screen.GlobalBasis.Orthonormalized().Inverse() * viewer.GlobalBasis.Orthonormalized();
                camera.GlobalTransform = new Transform3D(Entrance.Basis * turn, Entrance * eye);
                camera.SetPerspective(viewer.Fov, distance, ViewDistance);
                return;
            }

            camera.GlobalTransform = new Transform3D(Entrance.Basis, Entrance * eye);
            camera.SetFrustum(DoorHeight * Reach, new Vector2(-eye.X, -eye.Y), distance, ViewDistance);
        }
    }
}
