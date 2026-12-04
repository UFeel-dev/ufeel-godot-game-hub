using System.Collections.Generic;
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

        private readonly List<SurvivorArenaChunk> chunks = new();
        private SurvivorArenaSanctuary? sanctuary;
        private SurvivorArenaTheme theme = new();

        public SurvivorArenaTheme Theme
        {
            get => theme;
            set
            {
                theme = value;
                if (sanctuary != null)
                {
                    sanctuary.Theme = value;
                    sanctuary.QueueRedraw();
                }

                foreach (SurvivorArenaChunk chunk in chunks)
                {
                    chunk.Theme = value;
                    chunk.QueueRedraw();
                }

                QueueRedraw();
            }
        }

        public static SurvivorArena? Current { get; private set; }

        public static Vector2 ClampInside(Vector2 point, float margin)
        {
            Vector2 bounds = Vector2.One * (WorldExtent - margin);
            return point.Clamp(-bounds, bounds);
        }

        public override void _EnterTree()
        {
            Current = this;
        }

        public override void _ExitTree()
        {
            if (Current == this)
                Current = null;
        }

        public override void _Ready()
        {
            const float size = WorldExtent * 2f / ChunksPerSide;
            const int decorationsPerChunk = DecorationCount / (ChunksPerSide * ChunksPerSide);
            for (int y = 0; y < ChunksPerSide; y++)
            {
                for (int x = 0; x < ChunksPerSide; x++)
                {
                    SurvivorArenaChunk chunk = new() { Name = $"Chunk{x}_{y}", Theme = theme };
                    Vector2 origin = new(-WorldExtent + (x * size), -WorldExtent + (y * size));
                    chunk.Initialize(new Rect2(origin, size, size), DecorationSeed + (ulong)((y * ChunksPerSide) + x), decorationsPerChunk, SanctuaryRadius);
                    AddChild(chunk);
                    chunks.Add(chunk);
                }
            }

            sanctuary = new SurvivorArenaSanctuary { Name = "Sanctuary", Theme = theme };
            AddChild(sanctuary);
        }

        public override void _Draw()
        {
            Rect2 bounds = new(-WorldExtent, -WorldExtent, WorldExtent * 2f, WorldExtent * 2f);
            DrawRect(bounds, theme.Floor);
            DrawRect(bounds, theme.Border, false, 4f);
        }
    }
}
