using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorHazardField : Node2D
    {
        private const int Capacity = 32;
        private const float FadeSeconds = 0.3f;
        private const int Segments = 48;
        private const float RingWidth = 6f;

        private readonly Entry[] entries = new Entry[Capacity];
        private SurvivorGameManager? manager;
        private int activeCount;
        private bool drawnEmpty = true;

        private static SurvivorHazardField? Current { get; set; }

        public static void Pool(Vector2 center, float radius, float duration, float tickInterval, int damage, Color color)
        {
            Current?.Add(new Entry
            {
                Active = true,
                Center = center,
                StartRadius = radius,
                EndRadius = radius,
                Duration = duration,
                TickInterval = tickInterval,
                Damage = damage,
                Color = color,
            });
        }

        public static void Ring(Vector2 center, float startRadius, float endRadius, float duration, float tickInterval, int damage, Color color)
        {
            Current?.Add(new Entry
            {
                Active = true,
                IsRing = true,
                Center = center,
                StartRadius = startRadius,
                EndRadius = endRadius,
                Duration = duration,
                TickInterval = tickInterval,
                Damage = damage,
                Color = color,
            });
        }

        public void Initialize(SurvivorGameManager owner)
        {
            manager = owner;
        }

        public override void _EnterTree()
        {
            Current = this;
            ZIndex = 2;
        }

        public override void _ExitTree()
        {
            if (Current == this)
                Current = null;
        }

        public void Clear()
        {
            for (int i = 0; i < Capacity; i++)
                entries[i] = default;

            activeCount = 0;
            QueueRedraw();
        }

        public override void _PhysicsProcess(double delta)
        {
            if (manager?.IsPlaying != true || SurvivorPlayerController.Current is not SurvivorPlayerController player)
                return;

            float deltaTime = (float)delta;
            Vector2 target = player.GlobalPosition;
            activeCount = 0;
            for (int i = 0; i < Capacity; i++)
            {
                ref Entry entry = ref entries[i];
                if (!entry.Active)
                    continue;

                entry.Elapsed += deltaTime;
                if (entry.Elapsed >= entry.Duration)
                {
                    entry.Active = false;
                    continue;
                }

                activeCount++;
                entry.TickTimer -= deltaTime;
                if (entry.TickTimer > 0f)
                    continue;

                float radius = Radius(entry);
                bool inside = target.DistanceSquaredTo(entry.Center) <= radius * radius;
                if (inside != entry.IsRing)
                {
                    entry.TickTimer = entry.TickInterval;
                    manager.DamagePlayer(entry.Damage, entry.IsRing ? entry.Center : target);
                }
            }
        }

        public override void _Process(double delta)
        {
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
                if (!entry.Active)
                    continue;

                float fade = Mathf.Clamp(Mathf.Min(entry.Elapsed, entry.Duration - entry.Elapsed) / FadeSeconds, 0f, 1f);
                float radius = Radius(entry);
                float pulse = 0.8f + (0.2f * Mathf.Sin(entry.Elapsed * 6f));
                if (entry.IsRing)
                {
                    DrawArc(entry.Center, radius, 0f, Mathf.Tau, Segments * 2, new Color(entry.Color, 0.9f * fade), RingWidth, true);
                    DrawArc(entry.Center, radius + (RingWidth * 3f), 0f, Mathf.Tau, Segments * 2, new Color(entry.Color, 0.25f * fade), RingWidth * 4f, true);
                    continue;
                }

                DrawCircle(entry.Center, radius, new Color(entry.Color, 0.35f * fade * pulse));
                DrawArc(entry.Center, radius, 0f, Mathf.Tau, Segments, new Color(entry.Color, 0.8f * fade), 3f, true);
            }
        }

        private static float Radius(Entry entry)
        {
            return Mathf.Lerp(entry.StartRadius, entry.EndRadius, Mathf.Clamp(entry.Elapsed / entry.Duration, 0f, 1f));
        }

        private void Add(Entry entry)
        {
            for (int i = 0; i < Capacity; i++)
            {
                if (entries[i].Active)
                    continue;

                entries[i] = entry;
                activeCount++;
                return;
            }
        }

        private struct Entry
        {
            public bool Active;
            public bool IsRing;
            public Vector2 Center;
            public float StartRadius;
            public float EndRadius;
            public float Duration;
            public float Elapsed;
            public float TickInterval;
            public float TickTimer;
            public int Damage;
            public Color Color;
        }
    }
}
