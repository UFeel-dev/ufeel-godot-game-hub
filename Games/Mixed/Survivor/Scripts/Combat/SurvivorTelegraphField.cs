using System;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorTelegraphField : Node2D
    {
        public const float MinimumWarning = 0.5f;

        private const int Capacity = 96;
        private const int ArcSegments = 40;

        private readonly Entry[] entries = new Entry[Capacity];
        private SurvivorGameManager? manager;
        private int activeCount;
        private bool drawnEmpty = true;

        private static SurvivorTelegraphField? Current { get; set; }

        public static void Circle(Vector2 center, float radius, float warning, Color color, Action onComplete)
        {
            Current?.Add(center, center, radius, warning, color, onComplete, false);
        }

        public static void Line(Vector2 from, Vector2 to, float width, float warning, Color color, Action onComplete)
        {
            Current?.Add(from, to, width, warning, color, onComplete, true);
        }

        public void Initialize(SurvivorGameManager owner)
        {
            manager = owner;
        }

        public override void _EnterTree()
        {
            Current = this;
            ZIndex = 3;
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
            if (manager?.IsPlaying != true)
                return;

            float deltaTime = (float)delta;
            activeCount = 0;
            for (int i = 0; i < Capacity; i++)
            {
                ref Entry entry = ref entries[i];
                if (!entry.Active)
                    continue;

                entry.Elapsed += deltaTime;
                if (entry.Elapsed < entry.Warning)
                {
                    activeCount++;
                    continue;
                }

                Action? complete = entry.OnComplete;
                entry = default;
                complete?.Invoke();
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

                float progress = Mathf.Clamp(entry.Elapsed / entry.Warning, 0f, 1f);
                float pulse = 0.55f + (0.45f * Mathf.Sin(entry.Elapsed * 18f));
                Color edge = new(entry.Color, 0.5f + (0.5f * pulse));
                Color fill = new(entry.Color, 0.12f + (0.25f * progress));
                if (entry.IsLine)
                {
                    DrawLine(entry.From, entry.To, new Color(entry.Color, 0.15f), entry.Size);
                    DrawLine(entry.From, entry.From.Lerp(entry.To, progress), fill, entry.Size);
                    DrawLine(entry.From, entry.To, edge, 2f);
                    continue;
                }

                DrawCircle(entry.From, entry.Size, new Color(entry.Color, 0.1f));
                DrawCircle(entry.From, entry.Size * progress, fill);
                DrawArc(entry.From, entry.Size, 0f, Mathf.Tau, ArcSegments, edge, 3f, true);
            }
        }

        private void Add(Vector2 from, Vector2 to, float size, float warning, Color color, Action onComplete, bool isLine)
        {
            int slot = -1;
            for (int i = 0; i < Capacity; i++)
            {
                if (!entries[i].Active)
                {
                    slot = i;
                    break;
                }
            }

            if (slot < 0)
            {
                onComplete();
                return;
            }

            entries[slot] = new Entry
            {
                Active = true,
                From = from,
                To = to,
                Size = size,
                Warning = Mathf.Max(MinimumWarning, warning),
                Color = color,
                OnComplete = onComplete,
                IsLine = isLine,
            };
            activeCount++;
            SurvivorSounds.PlayAt(SurvivorSound.Telegraph, from);
        }

        private struct Entry
        {
            public bool Active;
            public bool IsLine;
            public Vector2 From;
            public Vector2 To;
            public float Size;
            public float Warning;
            public float Elapsed;
            public Color Color;
            public Action? OnComplete;
        }
    }
}
