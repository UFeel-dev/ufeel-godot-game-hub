using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorArenaChunk : Node2D
    {
        private const float GridSpacing = 128f;
        private const float EdgeMargin = 40f;

        private static readonly Color Grid = new(0.18f, 0.25f, 0.22f, 0.32f);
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

        private Rect2 bounds;
        private ulong seed;
        private int decorations;
        private float clearRadius;

        public void Initialize(Rect2 area, ulong decorationSeed, int decorationCount, float sanctuaryRadius)
        {
            bounds = area;
            seed = decorationSeed;
            decorations = decorationCount;
            clearRadius = sanctuaryRadius;
        }

        public override void _Draw()
        {
            DrawGrid();
            DrawDecorations();
        }

        private void DrawGrid()
        {
            const float extent = SurvivorArena.WorldExtent;
            float firstX = -extent + (Mathf.Ceil((bounds.Position.X + extent) / GridSpacing) * GridSpacing);
            float firstY = -extent + (Mathf.Ceil((bounds.Position.Y + extent) / GridSpacing) * GridSpacing);
            for (float x = firstX; x < bounds.End.X; x += GridSpacing)
                DrawLine(new Vector2(x, bounds.Position.Y), new Vector2(x, bounds.End.Y), Grid, 1f);

            for (float y = firstY; y < bounds.End.Y; y += GridSpacing)
                DrawLine(new Vector2(bounds.Position.X, y), new Vector2(bounds.End.X, y), Grid, 1f);
        }

        private void DrawDecorations()
        {
            RandomNumberGenerator random = new() { Seed = seed };
            const float limit = SurvivorArena.WorldExtent - EdgeMargin;
            for (int i = 0; i < decorations; i++)
            {
                Vector2 position = bounds.Position + new Vector2(random.Randf() * bounds.Size.X, random.Randf() * bounds.Size.Y);
                if (position.LengthSquared() < clearRadius * clearRadius || Mathf.Abs(position.X) > limit || Mathf.Abs(position.Y) > limit)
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
                DrawLine(position + new Vector2(blade * 2f, 0f), tip, Grass, 2f);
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
