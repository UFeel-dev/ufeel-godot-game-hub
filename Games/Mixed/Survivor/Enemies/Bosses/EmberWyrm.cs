using Godot;

namespace GameHub.Survivor
{
    public partial class EmberWyrm : SurvivorBossBase
    {
        private static readonly Color FireColor = new(1f, 0.5f, 0.15f);
        private static readonly Color LavaColor = new(1f, 0.3f, 0.05f);

        [Export] private Node2D body = null!;
        [Export] private float speed = 90f;
        [Export] private float preferredMinimum = 300f;
        [Export] private float preferredMaximum = 420f;
        [Export] private float attackRange = 700f;
        [Export] private int shotDamage = 1;
        [Export] private float spiralWarning = 0.7f;
        [Export] private int spiralShots = 24;
        [Export] private float spiralSeconds = 1.5f;
        [Export] private float spiralSpeed = 230f;
        [Export] private int poolCount = 4;
        [Export] private float poolRadius = 70f;
        [Export] private float poolWarning = 1f;
        [Export] private float poolSeconds = 4f;
        [Export] private float poolSpread = 170f;
        [Export] private float breathWarning = 0.8f;
        [Export] private float breathArc = 1.6f;
        [Export] private float breathSeconds = 1.2f;
        [Export] private int breathShots = 30;
        [Export] private float breathSpeed = 380f;
        [Export] private float breathRange = 600f;

        private float attackTimer = 2f;
        private int attackCount;
        private bool busy;
        private float spiralRemaining;
        private float breathRemaining;
        private float emitTimer;
        private float angle;
        private float sweepStart;

        protected override bool ValidateArchetypeConfiguration()
        {
            return body != null && speed > 0f && preferredMaximum > preferredMinimum && attackRange > 0f && shotDamage > 0 &&
                   spiralShots > 0 && spiralSeconds > 0f && spiralSpeed > 0f && poolCount > 0 && poolRadius > 0f && poolSeconds > 0f &&
                   breathShots > 0 && breathSeconds > 0f && breathSpeed > 0f && breathRange > 0f &&
                   spiralWarning >= SurvivorTelegraphField.MinimumWarning && poolWarning >= SurvivorTelegraphField.MinimumWarning &&
                   breathWarning >= SurvivorTelegraphField.MinimumWarning;
        }

        protected override Vector2 SteerBoss(float deltaTime)
        {
            Vector2 toTarget = Target.GlobalPosition - GlobalPosition;
            body.Rotation = Mathf.RotateToward(body.Rotation, toTarget.Angle(), deltaTime * 2.5f);
            if (spiralRemaining > 0f)
            {
                EmitSpiral(deltaTime);
                return Vector2.Zero;
            }

            if (breathRemaining > 0f)
            {
                EmitBreath(deltaTime);
                return Vector2.Zero;
            }

            if (!busy && !IsInvulnerable && Manager != null)
            {
                attackTimer -= deltaTime;
                if (attackTimer <= 0f && toTarget.LengthSquared() < attackRange * attackRange)
                    StartAttack();
            }

            return busy ? Vector2.Zero : KeepRange(preferredMinimum, preferredMaximum, speed);
        }

        private void StartAttack()
        {
            busy = true;
            attackCount++;
            int cycle = Phase >= 1 ? 3 : 2;
            switch (attackCount % cycle)
            {
                case 1:
                    Pools();
                    break;
                case 2:
                    Breath();
                    break;
                default:
                    Spiral();
                    break;
            }
        }

        private void Finish(float pause)
        {
            busy = false;
            attackTimer = pause * (Phase >= 2 ? 0.7f : 1f);
        }

        private void Spiral()
        {
            SurvivorTelegraphField.Circle(GlobalPosition, 150f, spiralWarning, FireColor, () =>
            {
                if (!IsInstanceValid(this) || !IsAlive)
                    return;

                spiralRemaining = spiralSeconds;
                emitTimer = 0f;
                angle = (float)GD.RandRange(0.0, Mathf.Tau);
            });
        }

        private void EmitSpiral(float deltaTime)
        {
            spiralRemaining -= deltaTime;
            emitTimer -= deltaTime;
            float interval = spiralSeconds / spiralShots;
            while (emitTimer <= 0f)
            {
                emitTimer += interval;
                Shoot(angle, spiralSpeed, spiralSeconds * 2.5f);
                if (Phase >= 2)
                    Shoot(angle + Mathf.Pi, spiralSpeed, spiralSeconds * 2.5f);

                angle += Mathf.Tau / spiralShots * 1.5f;
            }

            if (spiralRemaining <= 0f)
                Finish(2.4f);
        }

        private void Pools()
        {
            Vector2 center = Target.GlobalPosition;
            int damage = ScaledDamage(shotDamage);
            for (int i = 0; i < poolCount; i++)
            {
                Vector2 spot = i == 0 ? center : center + (Vector2.FromAngle((float)GD.RandRange(0.0, Mathf.Tau)) * (float)GD.RandRange(poolRadius, poolSpread));
                bool last = i == poolCount - 1;
                SurvivorTelegraphField.Circle(spot, poolRadius, poolWarning, LavaColor, () =>
                {
                    SurvivorSounds.PlayAt(SurvivorSound.ImpactFire, spot);
                    SurvivorHazardField.Pool(spot, poolRadius, poolSeconds, 0.6f, damage, LavaColor);
                    if (last && IsInstanceValid(this))
                        Finish(2.2f);
                });
            }
        }

        private void Breath()
        {
            Vector2 toTarget = (Target.GlobalPosition - GlobalPosition).Normalized();
            sweepStart = toTarget.Angle() - (breathArc / 2f);
            Vector2 from = GlobalPosition;
            SurvivorTelegraphField.Line(from, from + (Vector2.FromAngle(sweepStart) * breathRange), 40f, breathWarning, FireColor, () =>
            {
                if (!IsInstanceValid(this) || !IsAlive)
                    return;

                SurvivorSounds.PlayAt(SurvivorSound.CastFire, GlobalPosition);
                breathRemaining = breathSeconds;
                emitTimer = 0f;
            });
        }

        private void EmitBreath(float deltaTime)
        {
            breathRemaining -= deltaTime;
            emitTimer -= deltaTime;
            float interval = breathSeconds / breathShots;
            while (emitTimer <= 0f)
            {
                emitTimer += interval;
                float progress = 1f - Mathf.Clamp(breathRemaining / breathSeconds, 0f, 1f);
                Shoot(sweepStart + (breathArc * progress), breathSpeed, breathRange / breathSpeed);
            }

            if (breathRemaining <= 0f)
                Finish(2.6f);
        }

        private void Shoot(float direction, float projectileSpeed, float lifetime)
        {
            Vector2 heading = Vector2.FromAngle(direction);
            SurvivorEnemyProjectileField.Spawn(GlobalPosition + (heading * 30f), heading * projectileSpeed, ScaledDamage(shotDamage), 10f, FireColor, lifetime);
        }
    }
}
