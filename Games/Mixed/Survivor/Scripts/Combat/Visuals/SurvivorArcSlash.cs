using Godot;

namespace GameHub.Survivor
{
    /// <summary>A crescent that sweeps across its arc while the parent strike is active, with a bright leading edge.</summary>
    public partial class SurvivorArcSlash : Node2D
    {
        private const int Segments = 24;
        private const float MinimumSpan = 0.05f;

        private readonly Vector2[] crescent = new Vector2[(Segments + 1) * 2];

        [Export(PropertyHint.Range, "1,1000,1,or_greater")] private float outerRadius = 150f;
        [Export(PropertyHint.Range, "0,1000,1,or_greater")] private float innerRadius = 60f;
        [Export(PropertyHint.Range, "1,360,1")] private float arcDegrees = 160f;
        [Export] private Color color = new(1f, 1f, 1f, 0.5f);
        [Export] private Color edgeColor = Colors.White;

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
            float progress = 1f - Mathf.Pow(1f - strike.ActiveProgress, 3f);
            if (progress <= 0f)
                return;

            float half = Mathf.Min(Mathf.DegToRad(arcDegrees), Mathf.Tau - MinimumSpan) / 2f;
            float end = -half + (2f * half * progress);
            Vector2 edge = Vector2.FromAngle(end);
            if (end + half < MinimumSpan)
            {
                DrawLine(edge * innerRadius, edge * outerRadius, edgeColor, 4f, true);
                return;
            }

            for (int i = 0; i <= Segments; i++)
            {
                float angle = Mathf.Lerp(-half, end, (float)i / Segments);
                float taper = Mathf.Lerp(0.55f, 1f, (float)i / Segments);
                crescent[i] = Vector2.FromAngle(angle) * outerRadius;
                crescent[crescent.Length - 1 - i] = Vector2.FromAngle(angle) * Mathf.Lerp(outerRadius, innerRadius, taper);
            }

            DrawColoredPolygon(crescent, color);
            DrawLine(edge * innerRadius, edge * outerRadius, edgeColor, 4f, true);
            DrawArc(Vector2.Zero, outerRadius, -half, end, Segments, edgeColor, 3f, true);
        }
    }
}
