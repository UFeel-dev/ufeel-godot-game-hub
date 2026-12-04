using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorArena : Node2D
    {
        public const float WorldExtent = 5000f;

        private const float GridSpacing = 128f;
        private const int DecorationCount = 2200;
        private const float SanctuaryRadius = 520f;
        private const ulong DecorationSeed = 20261204;

        private static readonly Color Floor = new(0.055f, 0.085f, 0.08f, 1f);
        private static readonly Color Grid = new(0.18f, 0.25f, 0.22f, 0.32f);
        private static readonly Color Border = new(0.28f, 0.42f, 0.35f, 0.7f);
        private static readonly Color Sanctuary = new(0.075f, 0.12f, 0.11f, 0.72f);
        private static readonly Color Rune = new(0.3f, 0.65f, 0.52f, 0.36f);
        private static readonly Color Grass = new(0.22f, 0.42f, 0.27f, 0.75f);
        private static readonly Color Pebble = new(0.32f, 0.36f, 0.35f, 0.6f);
        private static readonly Color FlowerCenter = new(1f, 0.9f, 0.45f, 0.9f);
        private static readonly Color[] FlowerPetals =
        {
            new(0.95f, 0.55f, 0.7f, 0.85f),
            new(0.6f, 0.75f, 1f, 0.85f),
            new(1f, 0.95f, 0.85f, 0.85f),
            new(0.85f, 0.6f, 1f, 0.85f),
        };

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

            DrawDecorations();
            DrawCircle(Vector2.Zero, SanctuaryRadius, Sanctuary);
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

        private void DrawDecorations()
        {
            RandomNumberGenerator random = new() { Seed = DecorationSeed };
            const float extent = WorldExtent - 40f;
            for (int i = 0; i < DecorationCount; i++)
            {
                Vector2 position = new(random.RandfRange(-extent, extent), random.RandfRange(-extent, extent));
                if (position.LengthSquared() < SanctuaryRadius * SanctuaryRadius)
                    continue;

                float kind = random.Randf();
                if (kind < 0.55f)
                    DrawGrassTuft(position, random);
                else if (kind < 0.8f)
                    DrawFlower(position, FlowerPetals[random.RandiRange(0, FlowerPetals.Length - 1)]);
                else
                    DrawCircle(position, random.RandfRange(3f, 7f), Pebble);
            }
        }

        private void DrawGrassTuft(Vector2 position, RandomNumberGenerator random)
        {
            for (int blade = -1; blade <= 1; blade++)
            {
                Vector2 tip = position + new Vector2((blade * 5f) + random.RandfRange(-2f, 2f), -random.RandfRange(8f, 14f));
                DrawLine(position + new Vector2(blade * 2f, 0f), tip, Grass, 2f, true);
            }
        }

        private void DrawFlower(Vector2 position, Color petals)
        {
            for (int petal = 0; petal < 5; petal++)
                DrawCircle(position + (Vector2.FromAngle(petal * Mathf.Tau / 5f) * 4f), 3f, petals);

            DrawCircle(position, 2.2f, FlowerCenter);
        }
    }
}
