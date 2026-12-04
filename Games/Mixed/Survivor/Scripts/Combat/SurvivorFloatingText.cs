using System.Globalization;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorFloatingText : Node2D
    {
        private const int DamageCapacity = 128;
        private const int ShoutCapacity = 8;
        private const int CachedNumbers = 1000;
        private const int DamageFontSize = 18;
        private const int BigDamageFontSize = 26;
        private const int CriticalFontSize = 34;
        private const int ShoutFontSize = 30;
        private const int OutlineSize = 5;
        private const int BigHit = 5;
        private const float PopDuration = 0.12f;
        private const float MergeWindow = 0.25f;
        private const float MaxMergeAge = 0.8f;
        private const float DamageLifetime = 0.6f;
        private const float DamageRise = 70f;
        private const float ShoutLifetime = 0.9f;
        private const float ShoutRise = 40f;
        private const float ShoutStackWindow = 0.4f;
        private const float ShoutStackSpacing = 34f;
        private const float ShoutStackRadius = 220f;

        private static readonly Color DamageColor = new(1f, 1f, 1f);
        private static readonly Color BigDamageColor = new(1f, 0.82f, 0.25f);
        private static readonly Color CriticalColor = new(1f, 0.45f, 0.15f);
        private static readonly Color OutlineColor = new(0f, 0f, 0f, 0.85f);
        private static readonly Vector2 DamageOffset = new(0f, -24f);
        private static readonly Vector2 ShoutOffset = new(0f, -56f);
        private static readonly string[] Numbers = CreateNumbers();

        private readonly Entry[] damage = new Entry[DamageCapacity];
        private readonly Entry[] shouts = new Entry[ShoutCapacity];
        private readonly Font font = ThemeDB.FallbackFont;
        private int activeCount;
        private bool drawnEmpty = true;

        private static SurvivorFloatingText? Current { get; set; }

        public static void Damage(ulong sourceId, Vector2 globalPosition, int amount, bool critical)
        {
            Current?.AddDamage(sourceId, globalPosition, amount, critical);
        }

        public static void Shout(Vector2 globalPosition, string label, Color tint)
        {
            Current?.AddShout(globalPosition + ShoutOffset, label, tint);
        }

        public override void _EnterTree()
        {
            Current = this;
            ZIndex = 20;
        }

        public override void _ExitTree()
        {
            if (Current == this)
                Current = null;
        }

        public void Clear()
        {
            for (int i = 0; i < DamageCapacity; i++)
                damage[i].Active = false;

            for (int i = 0; i < ShoutCapacity; i++)
                shouts[i].Active = false;

            activeCount = 0;
            QueueRedraw();
        }

        public override void _Process(double delta)
        {
            float deltaTime = (float)delta;
            activeCount = Advance(damage, deltaTime) + Advance(shouts, deltaTime);
            SurvivorPerfCounters.FloatingTexts = activeCount;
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
            DrawEntries(damage);
            DrawEntries(shouts);
            DrawSetTransformMatrix(Transform2D.Identity);
        }

        private static string[] CreateNumbers()
        {
            string[] numbers = new string[CachedNumbers * 2];
            for (int i = 0; i < CachedNumbers; i++)
            {
                numbers[i] = i.ToString(CultureInfo.InvariantCulture);
                numbers[CachedNumbers + i] = numbers[i] + "!";
            }

            return numbers;
        }

        private static string NumberText(int amount, bool critical)
        {
            if (amount >= 0 && amount < CachedNumbers)
                return Numbers[(critical ? CachedNumbers : 0) + amount];

            return amount.ToString(CultureInfo.InvariantCulture) + (critical ? "!" : string.Empty);
        }

        private static int Advance(Entry[] entries, float deltaTime)
        {
            int active = 0;
            for (int i = 0; i < entries.Length; i++)
            {
                ref Entry entry = ref entries[i];
                if (!entry.Active)
                    continue;

                entry.Elapsed += deltaTime;
                entry.Age += deltaTime;
                entry.Position += Vector2.Up * entry.Rise * deltaTime;
                if (entry.Elapsed >= entry.Lifetime)
                {
                    entry.Active = false;
                    continue;
                }

                active++;
            }

            return active;
        }

        private static int OldestSlot(Entry[] entries, bool keepCritical)
        {
            int oldest = 0;
            float oldestElapsed = -1f;
            for (int i = 0; i < entries.Length; i++)
            {
                if (!entries[i].Active)
                    return i;

                if (keepCritical && entries[i].Critical)
                    continue;

                if (entries[i].Elapsed > oldestElapsed)
                {
                    oldest = i;
                    oldestElapsed = entries[i].Elapsed;
                }
            }

            return oldest;
        }

        private void AddDamage(ulong sourceId, Vector2 globalPosition, int amount, bool critical)
        {
            if (!critical)
            {
                for (int i = 0; i < DamageCapacity; i++)
                {
                    ref Entry entry = ref damage[i];
                    if (!entry.Active || entry.SourceId != sourceId || entry.Critical ||
                        entry.Elapsed > MergeWindow || entry.Age > MaxMergeAge)
                    {
                        continue;
                    }

                    entry.Amount += amount;
                    entry.Elapsed = 0f;
                    entry.Position = new Vector2(entry.Position.X, globalPosition.Y + DamageOffset.Y);
                    StyleDamage(ref entry);
                    return;
                }
            }

            ref Entry slot = ref damage[OldestSlot(damage, keepCritical: true)];
            slot = new Entry
            {
                Active = true,
                SourceId = sourceId,
                Amount = amount,
                Critical = critical,
                Position = globalPosition + DamageOffset + new Vector2((float)GD.RandRange(-10.0, 10.0), 0f),
                Lifetime = DamageLifetime,
                Rise = DamageRise,
            };
            StyleDamage(ref slot);
        }

        private void StyleDamage(ref Entry entry)
        {
            entry.FontSize = DamageFontSize;
            entry.Color = DamageColor;
            entry.PopScale = 1f;
            if (entry.Critical)
            {
                entry.FontSize = CriticalFontSize;
                entry.Color = CriticalColor;
                entry.PopScale = 1.6f;
            }
            else if (entry.Amount >= BigHit)
            {
                entry.FontSize = BigDamageFontSize;
                entry.Color = BigDamageColor;
                entry.PopScale = 1.3f;
            }

            SetText(ref entry, NumberText(entry.Amount, entry.Critical));
        }

        private void AddShout(Vector2 position, string label, Color tint)
        {
            int stacked = 0;
            for (int i = 0; i < ShoutCapacity; i++)
            {
                if (shouts[i].Active && shouts[i].Elapsed < ShoutStackWindow &&
                    shouts[i].Position.DistanceSquaredTo(position) < ShoutStackRadius * ShoutStackRadius)
                {
                    stacked++;
                }
            }

            ref Entry slot = ref shouts[OldestSlot(shouts, keepCritical: false)];
            slot = new Entry
            {
                Active = true,
                Position = position + new Vector2(0f, -ShoutStackSpacing * stacked),
                Lifetime = ShoutLifetime,
                Rise = ShoutRise,
                FontSize = ShoutFontSize,
                Color = tint,
                PopScale = 1.8f,
            };
            SetText(ref slot, label);
        }

        private void SetText(ref Entry entry, string text)
        {
            entry.Text = text;
            entry.HalfWidth = font.GetStringSize(text, HorizontalAlignment.Left, -1, entry.FontSize).X / 2f;
        }

        private void DrawEntries(Entry[] entries)
        {
            for (int i = 0; i < entries.Length; i++)
            {
                ref Entry entry = ref entries[i];
                if (!entry.Active)
                    continue;

                float pop = Mathf.Clamp(entry.Elapsed / PopDuration, 0f, 1f);
                float scale = Mathf.Lerp(entry.PopScale, 1f, pop);
                float alpha = Mathf.Clamp((entry.Lifetime - entry.Elapsed) / (entry.Lifetime * 0.4f), 0f, 1f);
                DrawSetTransform(entry.Position, 0f, new Vector2(scale, scale));
                Vector2 origin = new(-entry.HalfWidth, 0f);
                DrawStringOutline(font, origin, entry.Text, HorizontalAlignment.Left, -1, entry.FontSize, OutlineSize, new Color(OutlineColor, OutlineColor.A * alpha));
                DrawString(font, origin, entry.Text, HorizontalAlignment.Left, -1, entry.FontSize, new Color(entry.Color, alpha));
            }
        }

        private struct Entry
        {
            public bool Active;
            public bool Critical;
            public ulong SourceId;
            public int Amount;
            public string Text;
            public float HalfWidth;
            public int FontSize;
            public Color Color;
            public Vector2 Position;
            public float Elapsed;
            public float Age;
            public float Lifetime;
            public float Rise;
            public float PopScale;
        }
    }
}
