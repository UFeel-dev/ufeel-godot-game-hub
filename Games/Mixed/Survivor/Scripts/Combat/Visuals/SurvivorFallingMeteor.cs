using Godot;

namespace GameHub.Survivor
{
    /// <summary>A burning rock that falls onto the parent strike during its telegraph.</summary>
    public partial class SurvivorFallingMeteor : Node2D
    {
        private static readonly Vector2 FallOffset = new(-140f, -460f);
        private static readonly Color RockColor = new(0.35f, 0.2f, 0.15f);
        private static readonly Color FlameColor = new(1f, 0.55f, 0.15f, 0.85f);
        private static readonly Color CoreColor = new(1f, 0.9f, 0.45f);

        [Export(PropertyHint.Range, "1,200,1,or_greater")] private float rockRadius = 18f;

        private SurvivorStrike strike = null!;

        public override void _Ready()
        {
            strike = GetParent<SurvivorStrike>();
        }

        public override void _Process(double delta)
        {
            QueueRedraw();
        }

        public override void _Draw()
        {
            float progress = strike.WindupProgress;
            if (progress >= 1f)
                return;

            Vector2 rotatedOffset = FallOffset.Rotated(-GlobalRotation);
            Vector2 position = rotatedOffset * (1f - (progress * progress));
            Vector2 trailDirection = rotatedOffset.Normalized();
            DrawLine(position, position + (trailDirection * rockRadius * 4f), new Color(FlameColor, 0.4f), rockRadius * 1.4f, true);
            DrawCircle(position, rockRadius * 1.35f, FlameColor);
            DrawCircle(position, rockRadius, RockColor);
            DrawCircle(position - (trailDirection * rockRadius * 0.3f), rockRadius * 0.45f, CoreColor);
        }
    }
}
