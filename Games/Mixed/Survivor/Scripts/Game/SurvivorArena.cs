using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorArena : Node2D
    {
        public const float WorldExtent = 5000f;

        private const int ChunksPerSide = 10;
        private const int DecorationCount = 2200;
        private const float SanctuaryRadius = 520f;
        private const ulong DecorationSeed = 20261204;

        private static readonly Color Floor = new(0.055f, 0.085f, 0.08f, 1f);
        private static readonly Color Border = new(0.28f, 0.42f, 0.35f, 0.7f);

        public static Vector2 ClampInside(Vector2 point, float margin)
        {
            Vector2 bounds = Vector2.One * (WorldExtent - margin);
            return point.Clamp(-bounds, bounds);
        }

        public override void _Ready()
        {
            const float size = WorldExtent * 2f / ChunksPerSide;
            const int decorationsPerChunk = DecorationCount / (ChunksPerSide * ChunksPerSide);
            for (int y = 0; y < ChunksPerSide; y++)
            {
                for (int x = 0; x < ChunksPerSide; x++)
                {
                    SurvivorArenaChunk chunk = new() { Name = $"Chunk{x}_{y}" };
                    Vector2 origin = new(-WorldExtent + (x * size), -WorldExtent + (y * size));
                    chunk.Initialize(new Rect2(origin, size, size), DecorationSeed + (ulong)((y * ChunksPerSide) + x), decorationsPerChunk, SanctuaryRadius);
                    AddChild(chunk);
                }
            }

            AddChild(new SurvivorArenaSanctuary { Name = "Sanctuary" });
        }

        public override void _Draw()
        {
            Rect2 bounds = new(-WorldExtent, -WorldExtent, WorldExtent * 2f, WorldExtent * 2f);
            DrawRect(bounds, Floor);
            DrawRect(bounds, Border, false, 4f);
        }
    }
}
