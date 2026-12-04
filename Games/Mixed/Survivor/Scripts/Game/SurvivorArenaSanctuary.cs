using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorArenaSanctuary : Node2D
    {
        private const float Radius = 520f;

        private static readonly Color Fill = new(0.075f, 0.12f, 0.11f, 0.72f);
        private static readonly Color Rune = new(0.3f, 0.65f, 0.52f, 0.36f);

        public override void _Draw()
        {
            DrawCircle(Vector2.Zero, Radius, Fill);
            DrawArc(Vector2.Zero, 370f, 0f, Mathf.Tau, 96, Rune, 3f, true);
            DrawArc(Vector2.Zero, 500f, 0f, Mathf.Tau, 128, Rune, 2f, true);
            for (int i = 0; i < 8; i++)
            {
                Vector2 direction = Vector2.FromAngle(i * Mathf.Tau / 8f);
                DrawLine(direction * 390f, direction * 465f, Rune, 4f, true);
                DrawCircle(direction * 480f, 7f, Rune);
            }
        }
    }
}
