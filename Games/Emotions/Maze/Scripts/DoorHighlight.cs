using GameHub.Common;
using Godot;

namespace GameHub.Maze
{
    public sealed class DoorHighlight
    {
        private const float Width = 0.12f;
        private const float ChargedWidth = 0.22f;
        private const float FaceOffset = 0.05f;
        private const float PulseSpeed = 4f;
        private const float MinBrightness = 0.55f;

        private readonly Node3D frame;
        private readonly MeshInstance3D[] segments = new MeshInstance3D[3];
        private readonly StandardMaterial3D material = new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        private readonly Vector3[] corners = new Vector3[4];

        public DoorHighlight(Node owner)
        {
            frame = new Node3D { Name = "DoorHighlight", TopLevel = true, Visible = false };
            owner.AddChild(frame);
            BoxMesh box = new() { Size = Vector3.One };
            for (int i = 0; i < segments.Length; i++)
            {
                segments[i] = new MeshInstance3D { Mesh = box, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                frame.AddChild(segments[i]);
            }
        }

        public void Show(Node3D door, Vector3 roomCenter, Color color, float progress)
        {
            Transform3D transform = door.GlobalTransform;
            Vector3 front = transform * new Vector3(0f, 0f, 0.5f);
            Vector3 back = transform * new Vector3(0f, 0f, -0.5f);
            float face = (front - roomCenter).LengthSquared() < (back - roomCenter).LengthSquared() ? 0.5f : -0.5f;
            Vector3 outward = (face > 0f ? front - back : back - front).Normalized() * FaceOffset;

            corners[0] = (transform * new Vector3(-0.5f, -0.5f, face)) + outward;
            corners[1] = (transform * new Vector3(-0.5f, 0.5f, face)) + outward;
            corners[2] = (transform * new Vector3(0.5f, 0.5f, face)) + outward;
            corners[3] = (transform * new Vector3(0.5f, -0.5f, face)) + outward;

            float pulse = Mathf.Lerp(MinBrightness, 1f, (Mathf.Sin(GameTime.ScaledTime * PulseSpeed) + 1f) / 2f);
            Color glow = color.Lerp(Colors.White, progress * 0.5f) * pulse;
            glow.A = 1f;
            material.AlbedoColor = glow;

            float width = Mathf.Lerp(Width, ChargedWidth, progress);
            for (int i = 0; i < segments.Length; i++)
                Place(segments[i], corners[i], corners[i + 1], width);
            frame.Visible = true;
        }

        public void Hide()
        {
            frame.Visible = false;
        }

        public void Release()
        {
            frame.QueueFree();
        }

        private static void Place(MeshInstance3D segment, Vector3 from, Vector3 to, float width)
        {
            Vector3 along = to - from;
            float length = along.Length();
            Vector3 direction = along / length;
            Vector3 up = Mathf.Abs(direction.Dot(Vector3.Up)) > 0.99f ? Vector3.Forward : Vector3.Up;
            Basis basis = Basis.LookingAt(direction, up) * Basis.FromScale(new Vector3(width, width, length + width));
            segment.GlobalTransform = new Transform3D(basis, (from + to) / 2f);
        }
    }
}
