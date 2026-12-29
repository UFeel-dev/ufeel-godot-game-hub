using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public partial class ConsoleStand : Node3D
    {
        [Export] private Material bodyMaterial = null!;

        private readonly SubViewport view = new()
        {
            Name = "Screen",
            Size = (Vector2I)HubConsole.ScreenSize.ToGodot(),
            Disable3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once,
        };

        private HubConsole? console;

        public string? Hint => console?.Hint;

        public override void _Ready()
        {
            this.AddSolid(ConsoleModel.Body(), bodyMaterial);

            AddChild(view);

            StandardMaterial3D glass = new()
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                DisableFog = true,
                AlbedoTexture = view.GetTexture(),
            };
            AddChild(new MeshInstance3D
            {
                Name = "Glass",
                Mesh = new QuadMesh { Size = ConsoleModel.ScreenMeters.ToGodot() },
                MaterialOverride = glass,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Position = ConsoleModel.ScreenCenter.ToGodot(),
                Rotation = new Vector3(-ConsoleModel.Tilt, 0f, 0f),
            });

            Vector3 size = ConsoleModel.BodySize.ToGodot();
            StaticBody3D body = new() { Name = "Body" };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = new Vector3(0f, size.Y / 2f, 0f) });
            AddChild(body);

            foreach (Node child in GetChildren())
            {
                if (child is VisualInstance3D visual)
                    visual.Layers = RoomPortal.HubLayer;
            }
        }

        public void Setup(DoorMenu menu)
        {
            console = new HubConsole(new GodotUiLayer(UiKit.Shared, view, nameof(HubConsole), UiLayerOrder.Hud, false), menu);
        }

        public void Tick(bool usable)
        {
            System.Numerics.Vector2? point = usable ? Aim() : null;
            bool pressed = point != null && (KeyBinds.Down(KeyAction.Interact) || FrameInput.MousePressed);
            if (console?.Tick(point, pressed) == true)
                view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        }

        private System.Numerics.Vector2? Aim()
        {
            if (GetViewport().GetCamera3D() is not { } viewer)
                return null;

            Transform3D local = GlobalTransform.AffineInverse() * viewer.GlobalTransform;
            return ConsoleModel.Aim(local.Origin.ToNumerics(), (-local.Basis.Z).ToNumerics());
        }
    }
}
