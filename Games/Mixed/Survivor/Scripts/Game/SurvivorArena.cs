using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorArena : Node2D
    {
        public const float WorldExtent = 5000f;

        private const float GridSpacing = 128f;

        private static readonly Color Floor = new(0.055f, 0.085f, 0.08f, 1f);
        private static readonly Color Grid = new(0.18f, 0.25f, 0.22f, 0.32f);
        private static readonly Color Border = new(0.28f, 0.42f, 0.35f, 0.7f);
        private static readonly Color Sanctuary = new(0.075f, 0.12f, 0.11f, 0.72f);
        private static readonly Color Rune = new(0.3f, 0.65f, 0.52f, 0.36f);

        public static Vector2 ClampInside(Vector2 point, float margin)
        {
            Vector2 bounds = Vector2.One * (WorldExtent - margin);
            return point.Clamp(-bounds, bounds);
        }

        public override void _Draw()
        {
            Rect2 bounds = new(-WorldExtent, -WorldExtent, WorldExtent * 2f, WorldExtent * 2f);
            DrawRect(bounds, Floor);

            for (float x = -WorldExtent; x <= WorldExtent; x += GridSpacing)
                DrawLine(new Vector2(x, -WorldExtent), new Vector2(x, WorldExtent), Grid, 1f);

            for (float y = -WorldExtent; y <= WorldExtent; y += GridSpacing)
                DrawLine(new Vector2(-WorldExtent, y), new Vector2(WorldExtent, y), Grid, 1f);

            DrawCircle(Vector2.Zero, 520f, Sanctuary);
            DrawArc(Vector2.Zero, 370f, 0f, Mathf.Tau, 96, Rune, 3f, true);
            DrawArc(Vector2.Zero, 500f, 0f, Mathf.Tau, 128, Rune, 2f, true);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.Tau / 8f;
                Vector2 direction = Vector2.FromAngle(angle);
                DrawLine(direction * 390f, direction * 465f, Rune, 4f, true);
                DrawCircle(direction * 480f, 7f, Rune);
            }

            DrawRect(bounds, Border, false, 4f);
        }
    }
}
