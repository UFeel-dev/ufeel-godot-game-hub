using Godot;

namespace GameHub.Survivor
{
    /// <summary>A time ripple that sweeps the screen, then a tint and a slowly turning clock around the caster.</summary>
    public partial class SurvivorTimeWarp : Node2D
    {
        private const float RippleDuration = 0.6f;
        private const float RippleRadius = 1600f;
        private const float TintExtent = 4000f;
        private const float FadeDuration = 0.4f;
        private const float ClockRadius = 46f;
        private const int ClockTicks = 12;

        [Export] private Color tint = new(0.45f, 0.55f, 1f, 0.14f);
        [Export] private Color clockColor = new(0.75f, 0.82f, 1f, 0.9f);

        private SurvivorPlayerController caster = null!;
        private float duration;
        private float elapsed;

        public void Initialize(SurvivorPlayerController caster, float duration)
        {
            this.caster = caster;
            this.duration = duration;
        }

        public override void _Process(double delta)
        {
            elapsed += (float)delta;
            if (elapsed >= duration)
            {
                QueueFree();
                return;
            }

            GlobalPosition = caster.GlobalPosition;
            QueueRedraw();
        }

        public override void _Draw()
        {
            float strength = Mathf.Clamp(Mathf.Min(elapsed, duration - elapsed) / FadeDuration, 0f, 1f);
            DrawRect(new Rect2(-TintExtent, -TintExtent, TintExtent * 2f, TintExtent * 2f), new Color(tint, tint.A * strength));

            float rippleProgress = elapsed / RippleDuration;
            if (rippleProgress < 1f)
                DrawArc(Vector2.Zero, RippleRadius * rippleProgress, 0f, Mathf.Tau, 96, new Color(clockColor, 1f - rippleProgress), 10f, true);

            Color clock = new(clockColor, clockColor.A * strength);
            DrawArc(Vector2.Zero, ClockRadius, 0f, Mathf.Tau, 48, clock, 3f, true);
            for (int tick = 0; tick < ClockTicks; tick++)
            {
                Vector2 direction = Vector2.FromAngle(Mathf.Tau * tick / ClockTicks);
                DrawLine(direction * (ClockRadius - 7f), direction * ClockRadius, clock, 2f, true);
            }

            float handAngle = (Mathf.Tau * elapsed / duration) - (Mathf.Pi / 2f);
            DrawLine(Vector2.Zero, Vector2.FromAngle(handAngle) * (ClockRadius - 10f), clock, 3f, true);
        }
    }
}
