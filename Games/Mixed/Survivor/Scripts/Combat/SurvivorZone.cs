using Godot;

namespace GameHub.Survivor
{
    /// <summary>A lasting area that hits the enemies inside it on every tick, can pull them in, and can hit once more on expiry.</summary>
    public partial class SurvivorZone : Area2D
    {
        private const float FadeDuration = 0.25f;

        private SurvivorSpellContext context = null!;
        private float duration;
        private float tickInterval;
        private SurvivorHit? tickHit;
        private float pullSpeed;
        private SurvivorHit? expirationHit;
        private float elapsed;
        private float tickTimer;

        public void Initialize(
            SurvivorSpellContext context,
            float duration,
            float tickInterval,
            SurvivorHit? tickHit,
            float pullSpeed,
            SurvivorHit? expirationHit)
        {
            this.context = context;
            this.duration = duration;
            this.tickInterval = tickInterval;
            this.tickHit = tickHit;
            this.pullSpeed = pullSpeed;
            this.expirationHit = expirationHit;
            tickTimer = tickInterval;
            Scale = Vector2.One * context.AreaMultiplier;
            Modulate = new Color(1f, 1f, 1f, 0f);
        }

        public override void _PhysicsProcess(double delta)
        {
            if (context.IsPaused)
                return;

            float deltaTime = (float)delta;
            elapsed += deltaTime;
            Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(Mathf.Min(elapsed, duration - elapsed) / FadeDuration, 0f, 1f));

            Godot.Collections.Array<Node2D> bodies = GetOverlappingBodies();
            if (pullSpeed > 0f)
                PullTowardCenter(bodies, deltaTime);

            tickTimer -= deltaTime;
            if (tickTimer <= 0f)
            {
                tickTimer += tickInterval;
                HitAll(tickHit, bodies);
            }

            if (elapsed < duration)
                return;

            HitAll(expirationHit, bodies);
            QueueFree();
        }

        private void PullTowardCenter(Godot.Collections.Array<Node2D> bodies, float deltaTime)
        {
            foreach (Node2D body in bodies)
            {
                if (body is SurvivorEnemyBase enemy)
                    enemy.Pull(((GlobalPosition - enemy.GlobalPosition) / deltaTime).LimitLength(pullSpeed));
            }
        }

        private void HitAll(SurvivorHit? hit, Godot.Collections.Array<Node2D> bodies)
        {
            if (hit == null)
                return;

            foreach (Node2D body in bodies)
            {
                if (body is SurvivorEnemyBase enemy)
                    hit.Apply(context, enemy, GlobalPosition);
            }
        }
    }
}
