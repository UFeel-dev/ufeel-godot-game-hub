using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorBurst : Node2D
    {
        private const int Capacity = 64;
        private const int ShardCount = 8;
        private const int ArcSegments = 32;

        private readonly Entry[] entries = new Entry[Capacity];
        private int activeCount;
        private bool drawnEmpty = true;

        private static SurvivorBurst? Current { get; set; }

        public static void Spawn(Vector2 globalPosition, float radius, Color color, float lifetime = 0.35f)
        {
            Current?.Add(globalPosition, radius, color, lifetime);
        }

        public override void _EnterTree()
        {
            Current = this;
            ZIndex = 10;
        }

        public override void _ExitTree()
        {
            if (Current == this)
                Current = null;
        }

        public void Clear()
        {
            for (int i = 0; i < Capacity; i++)
                entries[i].Active = false;

            activeCount = 0;
            QueueRedraw();
        }

        public override void _Process(double delta)
        {
            float deltaTime = (float)delta;
            activeCount = 0;
            for (int i = 0; i < Capacity; i++)
            {
                ref Entry entry = ref entries[i];
                if (!entry.Active)
                    continue;

                entry.Elapsed += deltaTime;
                if (entry.Elapsed >= entry.Lifetime)
                    entry.Active = false;
                else
                    activeCount++;
            }

            SurvivorPerfCounters.Effects = activeCount;
            if (activeCount > 0)
            {
                drawnEmpty = false;
                QueueRedraw();
            }
            else if (!drawnEmpty)
            {
                drawnEmpty = true;
                QueueRedraw();
            }
        }

        public override void _Draw()
        {
            for (int i = 0; i < Capacity; i++)
            {
                ref Entry entry = ref entries[i];
                if (entry.Active)
                    DrawBurst(ref entry);
            }
        }

        private void Add(Vector2 position, float radius, Color color, float lifetime)
        {
            int slot = 0;
            float oldest = -1f;
            for (int i = 0; i < Capacity; i++)
            {
                if (!entries[i].Active)
                {
                    slot = i;
                    break;
                }

                float progress = entries[i].Elapsed / entries[i].Lifetime;
                if (progress > oldest)
                {
                    slot = i;
                    oldest = progress;
                }
            }

            entries[slot] = new Entry
            {
                Active = true,
                Position = position,
                Radius = radius,
                Color = color,
                Lifetime = lifetime,
                ShardOffset = (float)GD.RandRange(0.0, Mathf.Tau),
            };
        }

        private void DrawBurst(ref Entry entry)
        {
            float progress = entry.Elapsed / entry.Lifetime;
            float easeOut = 1f - ((1f - progress) * (1f - progress));
            Color faded = new(entry.Color, 1f - progress);
            float radius = entry.Radius;
            float width = Mathf.Max(2f, radius * 0.07f);
            Vector2 center = entry.Position;
            DrawCircle(center, radius * 0.4f * (1f - progress), faded);
            DrawArc(center, radius * easeOut, 0f, Mathf.Tau, ArcSegments, faded, width);
            for (int i = 0; i < ShardCount; i++)
            {
                float angle = entry.ShardOffset + (i * Mathf.Tau / ShardCount) + (Mathf.Sin(entry.ShardOffset * (i + 1)) * 0.3f);
                Vector2 direction = Vector2.FromAngle(angle);
                DrawLine(center + (direction * radius * 0.65f * easeOut), center + (direction * radius * 1.3f * easeOut), faded, width);
            }
        }

        private struct Entry
        {
            public bool Active;
            public Vector2 Position;
            public float Radius;
            public Color Color;
            public float Lifetime;
            public float Elapsed;
            public float ShardOffset;
        }
    }
}
