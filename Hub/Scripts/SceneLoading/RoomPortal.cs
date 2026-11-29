using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public partial class RoomPortal : MeshInstance3D
    {
        private const uint HubLayer = 1u << 1;
        private const float MinClipDistance = 0.05f;

        [Export] private Camera3D viewer = null!;
        [Export] private Node3D hubRoot = null!;
        [Export] private ShaderMaterial screen = null!;

        private SubViewport? viewport;
        private Camera3D? portalCamera;
        private Vector3 offset;
        private uint viewerMask;

        public override void _Ready()
        {
            ProcessPriority = 1000;
            SetLayer(hubRoot);
            foreach (Node light in hubRoot.FindChildren("*", nameof(Light3D), true, false))
                ((Light3D)light).LightCullMask = HubLayer;

            viewerMask = viewer.CullMask;
            viewer.CullMask = HubLayer;
            MaterialOverride = screen;
            Visible = false;
        }

        public override void _ExitTree()
        {
            Close();
        }

        public override void _Process(double delta)
        {
            if (portalCamera == null || viewport == null)
                return;

            Vector2 portalSize = new(GlobalBasis.X.Length(), GlobalBasis.Y.Length());
            int height = Mathf.Max(1, (int)GetViewport().GetVisibleRect().Size.Y);
            Vector2I size = new(Mathf.Max(1, Mathf.RoundToInt(height * portalSize.X / portalSize.Y)), height);
            if (viewport.Size != size)
                viewport.Size = size;

            Vector3 right = GlobalBasis.X.Normalized();
            Vector3 up = GlobalBasis.Y.Normalized();
            Vector3 normal = GlobalBasis.Z.Normalized();
            Vector3 center = GlobalPosition + offset;
            Vector3 eye = viewer.GlobalPosition + offset;
            float distance = (eye - center).Dot(normal);
            if (distance < MinClipDistance)
            {
                portalCamera.GlobalTransform = new Transform3D(viewer.GlobalBasis, eye);
                portalCamera.SetPerspective(viewer.Fov, viewer.Near, viewer.Far);
                return;
            }

            Vector3 toCenter = center - eye;
            portalCamera.GlobalTransform = new Transform3D(new Basis(right, up, normal), eye);
            portalCamera.SetFrustum(portalSize.Y, new Vector2(toCenter.Dot(right), toCenter.Dot(up)), distance, viewer.Far);
        }

        public void Open(Vector3 roomEntry, Node roomRoot, Environment? environment)
        {
            offset = roomEntry - HubLayout.HubEntry;
            foreach (Node light in roomRoot.FindChildren("*", nameof(Light3D), true, false))
                ((Light3D)light).LightCullMask &= ~HubLayer;

            viewport = new SubViewport { Name = "PortalView", RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
            AddChild(viewport);
            portalCamera = new Camera3D { Name = "PortalCamera", CullMask = viewerMask & ~HubLayer, Environment = environment, Current = true };
            viewport.AddChild(portalCamera);
            screen.SetShaderParameter("view", viewport.GetTexture());
            Visible = true;
        }

        public void Enter()
        {
            FirstPersonController player = GetPlayer();
            player.Teleport(player.GlobalPosition + offset);
            viewer.CullMask = viewerMask & ~HubLayer;
            Close();
        }

        public void Close()
        {
            if (viewport != null)
            {
                viewport.QueueFree();
                screen.SetShaderParameter("view", default(Variant));
            }

            viewport = null;
            portalCamera = null;
            Visible = false;
        }

        private static void SetLayer(Node root)
        {
            if (root is VisualInstance3D visual)
                visual.Layers = HubLayer;

            foreach (Node child in root.GetChildren())
                SetLayer(child);
        }

        private FirstPersonController GetPlayer()
        {
            Node parent = viewer;
            while (parent is not FirstPersonController)
                parent = parent.GetParent();

            return (FirstPersonController)parent;
        }
    }
}
