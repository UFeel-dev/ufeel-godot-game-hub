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

        public override void _Draw()
        {
            Rect2 bounds = new(-WorldExtent, -WorldExtent, WorldExtent * 2f, WorldExtent * 2f);
            DrawRect(bounds, Floor);

            for (float x = -WorldExtent; x <= WorldExtent; x += GridSpacing)
                DrawLine(new Vector2(x, -WorldExtent), new Vector2(x, WorldExtent), Grid, 1f);

            for (float y = -WorldExtent; y <= WorldExtent; y += GridSpacing)
                DrawLine(new Vector2(-WorldExtent, y), new Vector2(WorldExtent, y), Grid, 1f);

            DrawRect(bounds, Border, false, 4f);
        }
    }
}
