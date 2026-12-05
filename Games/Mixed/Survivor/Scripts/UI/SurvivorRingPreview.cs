using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorRingPreview : Node2D
    {
        public float Radius { get; set; } = 24f;

        public Color Color { get; set; } = Colors.White;

        public override void _Draw()
        {
            DrawArc(Vector2.Zero, Radius, 0f, Mathf.Tau, 48, Color, 3f, true);
        }
    }
}
