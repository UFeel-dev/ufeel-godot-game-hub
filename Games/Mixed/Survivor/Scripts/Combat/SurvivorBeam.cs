using System.Collections.Generic;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorBeam : Line2D
    {
        private const float Lifetime = 0.2f;
        private const float BeamWidth = 4f;

        private float timeLeft = Lifetime;

        public static void Spawn(SurvivorSpellContext context, IReadOnlyList<Vector2> globalPoints, Color color)
        {
            SurvivorBeam beam = new() { Width = BeamWidth, DefaultColor = color };
            foreach (Vector2 point in globalPoints)
                beam.AddPoint(point - globalPoints[0]);

            context.SpawnRunEntity(beam, globalPoints[0]);
        }

        public override void _Process(double delta)
        {
            timeLeft -= (float)delta;
            Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(timeLeft / Lifetime, 0f, 1f));
            if (timeLeft <= 0f)
                QueueFree();
        }
    }
}
