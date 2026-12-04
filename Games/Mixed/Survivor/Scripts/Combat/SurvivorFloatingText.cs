using System.Globalization;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorFloatingText : Node2D
    {
        private const int DamageFontSize = 18;
        private const int BigDamageFontSize = 26;
        private const int CriticalFontSize = 34;
        private const int ShoutFontSize = 30;
        private const int BigHit = 5;
        private const float PopDuration = 0.12f;

        private static readonly Color DamageColor = new(1f, 1f, 1f);
        private static readonly Color BigDamageColor = new(1f, 0.82f, 0.25f);
        private static readonly Color CriticalColor = new(1f, 0.45f, 0.15f);
        private static readonly Color OutlineColor = new(0f, 0f, 0f, 0.85f);

        private string text = string.Empty;
        private int fontSize;
        private Color color;
        private float lifetime;
        private float riseSpeed;
        private float popScale;
        private float elapsed;

        public static void Damage(Node parent, Vector2 globalPosition, int amount, bool critical)
        {
            int size = DamageFontSize;
            Color tint = DamageColor;
            if (critical)
            {
                size = CriticalFontSize;
                tint = CriticalColor;
            }
            else if (amount >= BigHit)
            {
                size = BigDamageFontSize;
                tint = BigDamageColor;
            }

            string label = amount.ToString(CultureInfo.InvariantCulture) + (critical ? "!" : string.Empty);
            Vector2 jitter = new((float)GD.RandRange(-10.0, 10.0), -24f);
            Spawn(parent, globalPosition + jitter, label, size, tint, 0.6f, 70f, critical ? 1.6f : 1f);
        }

        public static void Shout(Node parent, Vector2 globalPosition, string label, Color tint)
        {
            Spawn(parent, globalPosition + new Vector2(0f, -56f), label, ShoutFontSize, tint, 0.9f, 40f, 1.8f);
        }

        public override void _Process(double delta)
        {
            float deltaTime = (float)delta;
            elapsed += deltaTime;
            Position += Vector2.Up * riseSpeed * deltaTime;
            float pop = Mathf.Clamp(elapsed / PopDuration, 0f, 1f);
            Scale = Vector2.One * Mathf.Lerp(popScale, 1f, pop);
            Modulate = new Color(1f, 1f, 1f, Mathf.Clamp((lifetime - elapsed) / (lifetime * 0.4f), 0f, 1f));
            if (elapsed >= lifetime)
                QueueFree();
        }

        public override void _Draw()
        {
            Font font = ThemeDB.FallbackFont;
            Vector2 origin = new(-font.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize).X / 2f, 0f);
            DrawStringOutline(font, origin, text, HorizontalAlignment.Left, -1, fontSize, 5, OutlineColor);
            DrawString(font, origin, text, HorizontalAlignment.Left, -1, fontSize, color);
        }

        private static void Spawn(Node parent, Vector2 globalPosition, string label, int size, Color tint, float lifetime, float riseSpeed, float popScale)
        {
            SurvivorFloatingText floating = new()
            {
                text = label,
                fontSize = size,
                color = tint,
                lifetime = lifetime,
                riseSpeed = riseSpeed,
                popScale = popScale,
                ZIndex = 20,
            };
            floating.AddToGroup(SurvivorGameManager.RunEntityGroup);
            parent.AddChild(floating);
            floating.GlobalPosition = globalPosition;
        }
    }
}
