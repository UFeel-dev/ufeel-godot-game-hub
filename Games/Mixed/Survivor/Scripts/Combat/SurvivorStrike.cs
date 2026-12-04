using System.Collections.Generic;
using Godot;

namespace GameHub.Survivor
{
    /// <summary>A short-lived hitbox that strikes each enemy once: telegraph, active window, then fade.</summary>
    public partial class SurvivorStrike : Area2D
    {
        /// <summary>Gets the shortest active window: overlaps are only known two physics frames after spawning.</summary>
        public const float MinimumActiveDuration = 0.05f;

        private const float TelegraphAlpha = 0.3f;
        private const float FadeDuration = 0.2f;

        private readonly HashSet<SurvivorEnemyBase> struck = new();
        private SurvivorSpellContext context = null!;
        private SurvivorHit? hit;
        private float delay;
        private float activeDuration;
        private float startScale;
        private float areaMultiplier;
        private bool followCaster;
        private float elapsed;

        public void Initialize(
            SurvivorSpellContext context,
            SurvivorHit? hit,
            Vector2 direction,
            float delay,
            float activeDuration,
            float startScale,
            bool followCaster)
        {
            this.context = context;
            this.hit = hit;
            this.delay = delay;
            this.activeDuration = activeDuration;
            this.startScale = startScale;
            this.followCaster = followCaster;
            areaMultiplier = context.AreaMultiplier;
            Rotation = direction.Angle();
            Scale = Vector2.One * startScale * areaMultiplier;
            Modulate = new Color(1f, 1f, 1f, delay > 0f ? TelegraphAlpha : 1f);
        }

        public override void _PhysicsProcess(double delta)
        {
            if (context.IsPaused)
                return;

            elapsed += (float)delta;
            if (followCaster)
                GlobalPosition = context.Caster.GlobalPosition;

            if (elapsed < delay)
                return;

            float activeTime = elapsed - delay;
            if (activeTime <= activeDuration)
            {
                Scale = Vector2.One * Mathf.Lerp(startScale, 1f, activeTime / activeDuration) * areaMultiplier;
                Modulate = Colors.White;
                StrikeOverlappingEnemies();
                return;
            }

            float fadeProgress = (activeTime - activeDuration) / FadeDuration;
            Modulate = new Color(1f, 1f, 1f, 1f - fadeProgress);
            if (fadeProgress >= 1f)
                QueueFree();
        }

        private void StrikeOverlappingEnemies()
        {
            if (hit == null)
                return;

            foreach (Node2D body in GetOverlappingBodies())
            {
                if (body is SurvivorEnemyBase enemy && struck.Add(enemy))
                    hit.Apply(context, enemy, GlobalPosition);
            }
        }
    }
}
