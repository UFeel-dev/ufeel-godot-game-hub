using System.Collections.Generic;
using Godot;

namespace GameHub.Survivor
{
    /// <summary>A lasting area that hits the enemies inside it on every tick, can pull them in, and can hit once more on expiry.</summary>
    public partial class SurvivorZone : Area2D
    {
        private const float FadeDuration = 0.25f;
        private const float DriftRetargetInterval = 0.25f;

        [Export(PropertyHint.Range, "0,1000,1,or_greater")] private float expirationBurstRadius;
        [Export] private Color burstColor = Colors.White;

        private readonly List<SurvivorEnemyBase> inside = new();
        private SurvivorSpellContext context = null!;
        private SurvivorZoneSettings settings;
        private float elapsed;
        private float tickTimer;
        private float retargetTimer;
        private SurvivorEnemyBase? driftTarget;

        public override void _Ready()
        {
            BodyEntered += OnBodyEntered;
            BodyExited += OnBodyExited;
        }

        public void Initialize(SurvivorSpellContext context, SurvivorZoneSettings settings)
        {
            this.context = context;
            this.settings = settings;
            tickTimer = settings.TickInterval;
            Scale = Vector2.One * context.AreaMultiplier;
            Modulate = new Color(1f, 1f, 1f, 0f);
        }

        public override void _PhysicsProcess(double delta)
        {
            float deltaTime = (float)delta;
            if (deltaTime <= 0f)
                return;

            elapsed += deltaTime;
            Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(Mathf.Min(elapsed, settings.Duration - elapsed) / FadeDuration, 0f, 1f));
            Move(deltaTime);

            if (settings.PullSpeed > 0f)
                PullTowardCenter(deltaTime);

            tickTimer -= deltaTime;
            if (tickTimer <= 0f)
            {
                tickTimer += settings.TickInterval;
                HitAll(settings.TickHit);
            }

            if (elapsed < settings.Duration)
                return;

            HitAll(settings.ExpirationHit);
            if (expirationBurstRadius > 0f)
                SurvivorBurst.Spawn(GlobalPosition, expirationBurstRadius * Scale.X, burstColor, 0.45f);

            QueueFree();
        }

        private void Move(float deltaTime)
        {
            if (settings.FollowCaster)
            {
                GlobalPosition = context.Caster.GlobalPosition;
                return;
            }

            if (settings.DriftSpeed <= 0f)
                return;

            retargetTimer -= deltaTime;
            if (retargetTimer <= 0f || driftTarget is not { IsAlive: true, RegistryIndex: >= 0 })
            {
                retargetTimer = DriftRetargetInterval;
                driftTarget = SurvivorTargeting.FindNearestEnemy(GlobalPosition, float.PositiveInfinity);
            }

            if (driftTarget != null)
                GlobalPosition = GlobalPosition.MoveToward(driftTarget.GlobalPosition, settings.DriftSpeed * deltaTime);
        }

        private void PullTowardCenter(float deltaTime)
        {
            foreach (SurvivorEnemyBase enemy in inside)
            {
                if (enemy.IsAlive)
                    enemy.Pull(((GlobalPosition - enemy.GlobalPosition) / deltaTime).LimitLength(settings.PullSpeed));
            }
        }

        private void HitAll(SurvivorHit? hit)
        {
            if (hit == null)
                return;

            for (int i = inside.Count - 1; i >= 0; i--)
            {
                if (i < inside.Count && inside[i].IsAlive)
                    hit.Apply(context, inside[i], GlobalPosition);
            }
        }

        private void OnBodyEntered(Node2D body)
        {
            if (body is SurvivorEnemyBase enemy)
                inside.Add(enemy);
        }

        private void OnBodyExited(Node2D body)
        {
            if (body is SurvivorEnemyBase enemy)
                inside.Remove(enemy);
        }
    }
}
