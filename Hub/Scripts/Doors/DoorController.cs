using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public partial class DoorController : Node
    {
        private const float LabelOffset = 0.005f;
        private const float LabelHeight = 0.4f;
        private const float LabelRaise = 0.5f;
        private const float LabelWidthRatio = 0.9f;
        private const int LabelFontSize = 64;
        private const int LabelOutline = 13;

        [Export] private Door door = null!;
        [Export] private MeshInstance3D doorMesh = null!;

        public Color DoorColor { get; private set; } = Colors.White;

        public void ToggleDoor()
        {
            door.Toggle();
        }

        public void SetDoorColor(Color color)
        {
            DoorColor = color;
            if (doorMesh.GetSurfaceOverrideMaterial(0)?.Duplicate() is not BaseMaterial3D material)
                return;

            material.AlbedoColor = color;
            doorMesh.SetSurfaceOverrideMaterial(0, material);
        }

        public void ShowStatusLabel(string text)
        {
            Aabb bounds = door.GlobalTransform.AffineInverse() * doorMesh.GlobalTransform * doorMesh.GetAabb();
            Vector3 extents = bounds.Size / 2f;
            Vector3 center = bounds.GetCenter();
            bool depthIsX = extents.X < extents.Z;
            Vector3 normal = depthIsX ? Vector3.Right : Vector3.Back;
            float depth = (depthIsX ? extents.X : extents.Z) + LabelOffset;
            float width = (depthIsX ? extents.Z : extents.X) * 2f * LabelWidthRatio;
            Vector3 labelCenter = center + (extents.Y * LabelRaise * Vector3.Up);

            CreateLabel(text, labelCenter - (normal * depth), -normal, width);
            CreateLabel(text, labelCenter + (normal * depth), normal, width);
        }

        private void CreateLabel(string text, Vector3 localPosition, Vector3 outward, float width)
        {
            Label3D label = new()
            {
                Name = "StatusLabel",
                Text = text,
                FontSize = LabelFontSize,
                OutlineSize = LabelOutline,
                OutlineModulate = UiTheme.Backdrop,
                DoubleSided = false,
                Position = localPosition,
                Basis = Basis.LookingAt(-outward, Vector3.Up),
            };
            WorldText.Style(label, true, UiTheme.Danger);
            Vector2 size = label.Font.GetStringSize(text, HorizontalAlignment.Left, -1f, LabelFontSize);
            label.PixelSize = Mathf.Min(width / size.X, LabelHeight / size.Y);
            Callable.From(() =>
            {
                label.Layers = doorMesh.Layers;
                door.AddChild(label);
            }).CallDeferred();
        }
    }
}
