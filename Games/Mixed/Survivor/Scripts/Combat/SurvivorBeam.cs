using System.Collections.Generic;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorBeam : Line2D
    {
        private const float Lifetime = 0.22f;
        private const float BeamWidth = 4f;
        private const float GlowWidth = 12f;
        private const float GlowAlpha = 0.3f;
        private const float JagSpacing = 24f;
        private const float JagAmplitude = 10f;

        private float timeLeft = Lifetime;

        /// <summary>Draws a fading line through the points. A jagged beam zigzags like lightning.</summary>
        public static void Spawn(SurvivorSpellContext context, IReadOnlyList<Vector2> globalPoints, Color color, bool jagged)
        {
            SurvivorBeam beam = new() { Width = BeamWidth, DefaultColor = color, JointMode = LineJointMode.Round };
            Line2D glow = new() { Width = GlowWidth, DefaultColor = new Color(color, GlowAlpha), JointMode = LineJointMode.Round, ShowBehindParent = true };
            Vector2 origin = globalPoints[0];
            for (int i = 0; i < globalPoints.Count; i++)
            {
                if (jagged && i > 0)
                    AddJaggedSegment(beam, globalPoints[i - 1] - origin, globalPoints[i] - origin);

                beam.AddPoint(globalPoints[i] - origin);
            }

            glow.Points = beam.Points;
            beam.AddChild(glow);
            context.SpawnRunEntity(beam, origin);
        }

        public override void _Process(double delta)
        {
            timeLeft -= (float)delta;
            Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(timeLeft / Lifetime, 0f, 1f));
            if (timeLeft <= 0f)
                QueueFree();
        }

        private static void AddJaggedSegment(Line2D line, Vector2 from, Vector2 to)
        {
            Vector2 segment = to - from;
            int steps = Mathf.Max(1, Mathf.FloorToInt(segment.Length() / JagSpacing));
            Vector2 normal = segment.Orthogonal().Normalized();
            for (int step = 1; step < steps; step++)
            {
                float offset = (float)GD.RandRange(-JagAmplitude, JagAmplitude);
                line.AddPoint(from + (segment * step / steps) + (normal * offset));
            }
        }
    }
}
