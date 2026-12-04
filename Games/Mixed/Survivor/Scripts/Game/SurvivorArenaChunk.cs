using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorArenaChunk : Node2D
    {
        private const float GridSpacing = 128f;
        private const float EdgeMargin = 40f;

        private Rect2 bounds;
        private ulong seed;
        private int decorations;
        private float clearRadius;

        public SurvivorArenaTheme Theme { get; set; } = new();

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
                DrawLine(new Vector2(x, bounds.Position.Y), new Vector2(x, bounds.End.Y), Theme.Grid, 1f);

            for (float y = firstY; y < bounds.End.Y; y += GridSpacing)
                DrawLine(new Vector2(bounds.Position.X, y), new Vector2(bounds.End.X, y), Theme.Grid, 1f);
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

                switch (Theme.Pick(random.Randf()))
                {
                    case SurvivorDecoration.Tuft:
                        DrawGrassTuft(position, random);
                        break;
                    case SurvivorDecoration.Flower:
                        DrawFlower(position, Theme.Petals.Count == 0 ? Theme.FlowerCenter : Theme.Petals[random.RandiRange(0, Theme.Petals.Count - 1)]);
                        break;
                    case SurvivorDecoration.Pebble:
                        DrawCircle(position, random.RandfRange(3f, 7f), Theme.Pebble);
                        break;
                    case SurvivorDecoration.Crack:
                        DrawCrack(position, random);
                        break;
                    case SurvivorDecoration.Ember:
                        DrawCircle(position, random.RandfRange(4f, 7f), new Color(Theme.Ember, Theme.Ember.A * 0.3f));
                        DrawCircle(position, random.RandfRange(1.5f, 2.5f), Theme.Ember);
                        break;
                    default:
                        DrawBone(position, random);
                        break;
                }
            }
        }

        private void DrawGrassTuft(Vector2 position, RandomNumberGenerator random)
        {
            for (int blade = -1; blade <= 1; blade++)
            {
                Vector2 tip = position + new Vector2((blade * 5f) + random.RandfRange(-2f, 2f), -random.RandfRange(8f, 14f));
                DrawLine(position + new Vector2(blade * 2f, 0f), tip, Theme.Tuft, 2f);
            }
        }

        private void DrawFlower(Vector2 position, Color petals)
        {
            for (int petal = 0; petal < 5; petal++)
                DrawCircle(position + (Vector2.FromAngle(petal * Mathf.Tau / 5f) * 4f), 3f, petals);

            DrawCircle(position, 2.2f, Theme.FlowerCenter);
        }

        private void DrawCrack(Vector2 position, RandomNumberGenerator random)
        {
            Vector2 point = position;
            float angle = random.RandfRange(0f, Mathf.Tau);
            for (int segment = 0; segment < 4; segment++)
            {
                angle += random.RandfRange(-0.7f, 0.7f);
                Vector2 next = point + (Vector2.FromAngle(angle) * random.RandfRange(8f, 16f));
                DrawLine(point, next, Theme.Crack, 2f);
                point = next;
            }
        }

        private void DrawBone(Vector2 position, RandomNumberGenerator random)
        {
            Vector2 axis = Vector2.FromAngle(random.RandfRange(0f, Mathf.Tau)) * 7f;
            DrawLine(position - axis, position + axis, Theme.Bone, 2.5f);
            DrawCircle(position - axis, 2.5f, Theme.Bone);
            DrawCircle(position + axis, 2.5f, Theme.Bone);
        }
    }
}
