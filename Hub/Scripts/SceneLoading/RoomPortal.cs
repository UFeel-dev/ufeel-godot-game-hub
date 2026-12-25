using System;
using GameHub.Common;
using Godot;
using Environment = Godot.Environment;

namespace GameHub.Hub
{
    public partial class RoomPortal : MeshInstance3D
    {
        public const uint HubLayer = 1u << 1;
        private const float SettleDistance = 1.2f;
        private const float CrossMargin = 0.03f;
        private const float ScreenDepth = 0.5f;
        private const float ScreenInset = 0.998f;
        private const float ResolutionSteps = 4f;

        [Export] private Camera3D viewer = null!;
        [Export] private Node3D hubRoot = null!;
        [Export] private ShaderMaterial screen = null!;

        private SubViewport? viewport;
        private Camera3D? portalCamera;
        private MeshInstance3D? roomScreen;
        private SpotLight3D? mirrorLight;
        private Environment? hubEnvironment;
        private Environment? roomEnvironment;
        private Vector3 offset;
        private uint viewerMask;
        private uint flashlightMask;
        private bool settled;

        public event Action<bool>? Crossed;

        public event Action<bool>? Settled;

        public bool InRoom { get; private set; }

        public Vector3 RoomOffset => InRoom ? offset : Vector3.Zero;

        public Node3D HubRoot => hubRoot;

        public ShaderMaterial Screen => screen;

        public override void _Ready()
        {
            ProcessPriority = 1000;
            SetLayer(hubRoot);
            foreach (Node light in hubRoot.FindChildren("*", nameof(Light3D), true, false))
                ((Light3D)light).LightCullMask = HubLayer;

            viewerMask = viewer.CullMask;
            viewer.CullMask = HubLayer;
            Mesh = ScreenMesh();
            MaterialOverride = screen;
            Visible = false;
        }

        public override void _ExitTree()
        {
            Close();
        }

        public override void _Process(double delta)
        {
            if (viewport == null || portalCamera == null)
                return;

            Vector3 door = InRoom ? GlobalPosition + offset : GlobalPosition;
            float side = (viewer.GlobalPosition - door).Dot(GlobalBasis.Z.Normalized());
            if (InRoom ? side > CrossMargin : side < -CrossMargin)
            {
                Cross();
            }
            else if (!settled && Mathf.Abs(side) > SettleDistance)
            {
                settled = true;
                Settled?.Invoke(InRoom);
                if (viewport == null)
                    return;
            }

            UpdateView();
        }

        public void Open(Vector3 roomEntry, Node roomRoot, Environment? hub, Environment? room)
        {
            Vector3 normal = GlobalBasis.Z.Normalized();
            offset = roomEntry - HubLayout.HubEntry - (normal * (GlobalPosition - HubLayout.HubEntry).Dot(normal));
            hubEnvironment = hub;
            roomEnvironment = room;
            foreach (Node light in roomRoot.FindChildren("*", nameof(Light3D), true, false))
                ((Light3D)light).LightCullMask &= ~HubLayer;

            InRoom = false;
            settled = true;
            Build();
        }

        public void Wake()
        {
            settled = true;
            Build();
        }

        public void Sleep()
        {
            Release();
        }

        public void Close()
        {
            Release();
            InRoom = false;
            viewer.CullMask = HubLayer;
            hubEnvironment = null;
            roomEnvironment = null;
        }

        private static void SetLayer(Node root)
        {
            if (root is VisualInstance3D visual)
                visual.Layers = HubLayer;

            foreach (Node child in root.GetChildren())
                SetLayer(child);
        }

        private void Build()
        {
            Release();
            viewport = new SubViewport { Name = "PortalView", UseDebanding = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
            AddChild(viewport);
            portalCamera = new Camera3D { Name = "PortalCamera", Current = true };
            viewport.AddChild(portalCamera);
            screen.SetShaderParameter("view", viewport.GetTexture());
            roomScreen = new MeshInstance3D { Name = "RoomScreen", Mesh = Mesh, MaterialOverride = screen, CastShadow = ShadowCastingSetting.Off };
            GetParent().AddChild(roomScreen);
            roomScreen.GlobalTransform = new Transform3D(GlobalBasis.Rotated(Vector3.Up, Mathf.Pi), GlobalPosition + offset);
            SpotLight3D? flashlight = GetPlayer().Flashlight;
            if (flashlight != null)
            {
                flashlightMask = flashlight.LightCullMask;
                mirrorLight = (SpotLight3D)flashlight.Duplicate();
                mirrorLight.Name = "PortalFlashlight";
                GetParent().AddChild(mirrorLight);
            }

            ShowSide();
        }

        private void Release()
        {
            if (viewport != null)
            {
                viewport.QueueFree();
                screen.SetShaderParameter("view", default(Variant));
            }

            roomScreen?.QueueFree();
            mirrorLight?.QueueFree();
            viewport = null;
            portalCamera = null;
            roomScreen = null;
            mirrorLight = null;
            Visible = false;
        }

        private static ArrayMesh ScreenMesh()
        {
            Godot.Collections.Array arrays = new BoxMesh { Size = new Vector3(ScreenInset, ScreenInset, ScreenDepth) }.GetMeshArrays();
            Vector3[] vertices = (Vector3[])arrays[(int)Mesh.ArrayType.Vertex];
            for (int i = 0; i < vertices.Length; i++)
                vertices[i].Z -= ScreenDepth / 2f;

            arrays[(int)Mesh.ArrayType.Vertex] = vertices;
            ArrayMesh mesh = new();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            return mesh;
        }

        private void Cross()
        {
            FirstPersonController player = GetPlayer();
            player.Teleport(player.GlobalPosition + (InRoom ? -offset : offset));
            InRoom = !InRoom;
            settled = false;
            viewer.CullMask = InRoom ? viewerMask & ~HubLayer : HubLayer;
            ShowSide();
            Crossed?.Invoke(InRoom);
        }

        private void ShowSide()
        {
            Visible = !InRoom;
            if (roomScreen != null)
                roomScreen.Visible = InRoom;

            if (portalCamera != null)
            {
                portalCamera.CullMask = InRoom ? HubLayer : viewerMask & ~HubLayer;
                portalCamera.Environment = InRoom ? hubEnvironment : roomEnvironment;
            }

            if (mirrorLight != null)
                mirrorLight.LightCullMask = flashlightMask & (InRoom ? HubLayer : ~HubLayer);
        }

        private void UpdateView()
        {
            Vector2 portalSize = new(GlobalBasis.X.Length(), GlobalBasis.Y.Length());
            Vector3 shift = InRoom ? -offset : offset;
            SpotLight3D? flashlight = GetPlayer().Flashlight;
            if (mirrorLight != null && flashlight != null)
            {
                mirrorLight.Visible = flashlight.IsVisibleInTree();
                mirrorLight.LightEnergy = flashlight.LightEnergy;
                mirrorLight.GlobalTransform = flashlight.GlobalTransform.Translated(shift);
            }

            Vector3 normal = GlobalBasis.Z.Normalized();
            Vector3 facing = InRoom ? normal : -normal;
            Vector3 right = InRoom ? -GlobalBasis.X.Normalized() : GlobalBasis.X.Normalized();
            Vector3 up = GlobalBasis.Y.Normalized();
            Vector3 center = InRoom ? GlobalPosition : GlobalPosition + offset;
            Vector3 eye = viewer.GlobalPosition + shift;
            float distance = (center - eye).Dot(facing);
            bool close = distance < viewer.Near;
            screen.SetShaderParameter("screen_space", close);
            Vector2I screenSize = ((Vector2I)GetViewport().GetVisibleRect().Size).Max(Vector2I.One);
            viewport!.RenderTargetUpdateMode = close || IsOnScreen(portalSize) ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
            float share = portalSize.Y / (2f * Mathf.Max(distance, viewer.Near) * Mathf.Tan(Mathf.DegToRad(viewer.Fov) / 2f));
            float height = screenSize.Y * Mathf.Clamp(Mathf.Ceil(share * ResolutionSteps) / ResolutionSteps, 1f / ResolutionSteps, 1f);
            Vector2I size = close ? screenSize : new Vector2I(Mathf.Max(1, Mathf.RoundToInt(height * portalSize.X / portalSize.Y)), Mathf.RoundToInt(height));
            if (viewport.Size != size)
                viewport.Size = size;

            if (close)
            {
                portalCamera!.GlobalTransform = new Transform3D(viewer.GlobalBasis, eye);
                portalCamera.SetPerspective(viewer.Fov, viewer.Near, viewer.Far);
                return;
            }

            Vector3 toCenter = center - eye;
            portalCamera!.GlobalTransform = new Transform3D(new Basis(right, up, -facing), eye);
            portalCamera.SetFrustum(portalSize.Y, new Vector2(toCenter.Dot(right), toCenter.Dot(up)), distance, viewer.Far);
        }

        private bool IsOnScreen(Vector2 portalSize)
        {
            Vector3 middle = InRoom ? GlobalPosition + offset : GlobalPosition;
            Vector3 right = GlobalBasis.X.Normalized() * portalSize.X / 2f;
            Vector3 up = GlobalBasis.Y.Normalized() * portalSize.Y / 2f;
            foreach (Plane plane in viewer.GetFrustum())
            {
                if (plane.IsPointOver(middle - right - up) && plane.IsPointOver(middle - right + up) &&
                    plane.IsPointOver(middle + right - up) && plane.IsPointOver(middle + right + up))
                {
                    return false;
                }
            }

            return true;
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
