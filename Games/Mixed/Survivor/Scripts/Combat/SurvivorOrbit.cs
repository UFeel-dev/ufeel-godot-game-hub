using System.Collections.Generic;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorOrbit : Node2D
    {
        private const float FadeSeconds = 0.25f;

        private readonly List<SurvivorEnemyBase> nearby = new();
        private readonly Dictionary<ulong, float> lastHits = new();
        private SurvivorSpellContext context = null!;
        private SurvivorHit hit = null!;
        private int blades;
        private float radius;
        private float angularSpeed;
        private float duration;
        private float bladeRadius;
        private float hitInterval;
        private Color color;
        private float elapsed;
        private float angle;

        public void Initialize(SurvivorSpellContext spellContext, SurvivorHit bladeHit, int bladeCount, float orbitRadius, float speed, float lifetime, float size, float interval, Color tint)
        {
            context = spellContext;
            hit = bladeHit;
            blades = bladeCount;
            radius = orbitRadius;
            angularSpeed = speed;
            duration = lifetime;
            bladeRadius = size;
            hitInterval = interval;
            color = tint;
            ZIndex = 9;
        }

        public override void _Process(double delta)
        {
            GlobalPosition = context.Caster.GlobalPosition;
            QueueRedraw();
        }

        public override void _PhysicsProcess(double delta)
        {
            float deltaTime = (float)delta;
            elapsed += deltaTime;
            angle += angularSpeed * deltaTime;
            if (elapsed >= duration)
            {
                QueueFree();
                return;
            }

            Vector2 center = context.Caster.GlobalPosition;
            for (int i = 0; i < blades; i++)
            {
                Vector2 blade = center + (Vector2.FromAngle(angle + (Mathf.Tau * i / blades)) * radius);
                SurvivorTargeting.EnemiesWithin(blade, bladeRadius, nearby);
                foreach (SurvivorEnemyBase enemy in nearby)
                {
                    ulong id = enemy.GetInstanceId();
                    if (!enemy.IsAlive || (lastHits.TryGetValue(id, out float last) && elapsed - last < hitInterval))
                        continue;

                    lastHits[id] = elapsed;
                    hit.Apply(context, enemy, blade);
                }
            }
        }

        public override void _Draw()
        {
            float alpha = Mathf.Clamp(Mathf.Min(elapsed, duration - elapsed) / FadeSeconds, 0f, 1f);
            DrawArc(Vector2.Zero, radius, 0f, Mathf.Tau, 48, new Color(color, 0.18f * alpha), bladeRadius * 0.6f, true);
            for (int i = 0; i < blades; i++)
            {
                float bladeAngle = angle + (Mathf.Tau * i / blades);
                Vector2 tip = Vector2.FromAngle(bladeAngle) * radius;
                Vector2 tangent = Vector2.FromAngle(bladeAngle + (Mathf.Pi / 2f)) * bladeRadius;
                Vector2 outward = Vector2.FromAngle(bladeAngle) * bladeRadius * 0.35f;
                DrawColoredPolygon(new[] { tip + tangent, tip + outward, tip - (tangent * 0.4f), tip - outward }, new Color(color, alpha));
            }
        }
    }
}
