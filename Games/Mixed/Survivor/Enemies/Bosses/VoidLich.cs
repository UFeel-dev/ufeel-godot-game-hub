using Godot;

namespace GameHub.Survivor
{
    public partial class VoidLich : SurvivorBossBase
    {
        private static readonly Color VoidColor = new(0.7f, 0.4f, 1f);

        [Export] private SurvivorEnemyDefinition? clone;
        [Export] private float speed = 60f;
        [Export] private float preferredMinimum = 260f;
        [Export] private float preferredMaximum = 380f;
        [Export] private float attackRange = 750f;
        [Export] private int shotDamage = 1;
        [Export] private float teleportWarning = 0.7f;
        [Export] private float teleportDistance = 300f;
        [Export] private int burstShots = 10;
        [Export] private float burstSpeed = 220f;
        [Export] private int homingCount = 3;
        [Export] private float homingSpeed = 150f;
        [Export] private float homingTurn = 1.6f;
        [Export] private float homingLifetime = 5f;
        [Export] private int cloneCount = 2;
        [Export] private float ringWarning = 1.5f;
        [Export] private float ringStart = 560f;
        [Export] private float ringEnd = 200f;
        [Export] private float ringSeconds = 7f;

        private float attackTimer = 2f;
        private int attackCount;
        private bool busy;

        protected override bool ValidateArchetypeConfiguration()
        {
            return clone != null && speed > 0f && preferredMaximum > preferredMinimum && attackRange > 0f && shotDamage > 0 &&
                   teleportDistance > 0f && burstShots > 0 && burstSpeed > 0f && homingCount > 0 && homingSpeed > 0f &&
                   homingLifetime > 0f && cloneCount > 0 && ringStart > ringEnd && ringEnd > 0f && ringSeconds > 0f &&
                   teleportWarning >= SurvivorTelegraphField.MinimumWarning && ringWarning >= SurvivorTelegraphField.MinimumWarning;
        }

        protected override Vector2 SteerBoss(float deltaTime)
        {
            Vector2 toTarget = Target.GlobalPosition - GlobalPosition;
            if (!busy && !IsInvulnerable && Manager != null)
            {
                attackTimer -= deltaTime;
                if (attackTimer <= 0f && toTarget.LengthSquared() < attackRange * attackRange)
                    StartAttack(Manager);
            }

            return busy ? Vector2.Zero : KeepRange(preferredMinimum, preferredMaximum, speed);
        }

        private void StartAttack(SurvivorGameManager manager)
        {
            busy = true;
            attackCount++;
            if (Phase >= 2 && attackCount % 4 == 0)
                Ring();
            else if (Phase >= 1 && attackCount % 3 == 0)
                Clones(manager);
            else if (attackCount % 2 == 0)
                Homing();
            else
                Teleport();
        }

        private void Finish(float pause)
        {
            busy = false;
            attackTimer = pause * (Phase >= 2 ? 0.75f : 1f);
        }

        private void Teleport()
        {
            Vector2 destination = SurvivorArena.ClampInside(
                Target.GlobalPosition + (Vector2.FromAngle((float)GD.RandRange(0.0, Mathf.Tau)) * teleportDistance),
                BodyRadius);
            SurvivorSounds.PlayAt(SurvivorSound.Blink, GlobalPosition);
            SurvivorTelegraphField.Circle(destination, 48f, teleportWarning, VoidColor, () =>
            {
                if (!IsInstanceValid(this) || !IsAlive)
                    return;

                GlobalPosition = destination;
                SurvivorSounds.PlayAt(SurvivorSound.Blink, destination);
                float start = (float)GD.RandRange(0.0, Mathf.Tau);
                for (int i = 0; i < burstShots; i++)
                    Shoot(Vector2.FromAngle(start + (Mathf.Tau * i / burstShots)) * burstSpeed, 0f, 3f);

                Finish(2f);
            });
        }

        private void Homing()
        {
            SurvivorTelegraphField.Circle(GlobalPosition, 90f, 0.6f, VoidColor, () =>
            {
                if (!IsInstanceValid(this) || !IsAlive)
                    return;

                int count = homingCount + (Phase >= 1 ? 2 : 0);
                Vector2 toTarget = (Target.GlobalPosition - GlobalPosition).Normalized();
                SurvivorSounds.PlayAt(SurvivorSound.EnemyShot, GlobalPosition);
                for (int i = 0; i < count; i++)
                {
                    float spread = (i - ((count - 1) / 2f)) * 0.5f;
                    Shoot(toTarget.Rotated(spread) * homingSpeed, homingTurn, homingLifetime);
                }

                Finish(2.4f);
            });
        }

        private void Clones(SurvivorGameManager manager)
        {
            SurvivorSounds.PlayAt(SurvivorSound.Summon, GlobalPosition);
            for (int i = 0; i < cloneCount; i++)
            {
                Vector2 point = SurvivorArena.ClampInside(GlobalPosition + (Vector2.FromAngle(Mathf.Tau * i / cloneCount) * 120f), 40f);
                bool last = i == cloneCount - 1;
                SurvivorTelegraphField.Circle(point, 32f, 0.8f, VoidColor, () =>
                {
                    if (!IsInstanceValid(this) || !IsAlive)
                        return;

                    manager.SpawnDirector.SpawnAtDeferred(clone!, point, point);
                    if (last)
                        Finish(2f);
                });
            }
        }

        private void Ring()
        {
            Vector2 center = Target.GlobalPosition;
            int damage = ScaledDamage(shotDamage);
            SurvivorTelegraphField.Circle(center, ringStart, ringWarning, VoidColor, () =>
            {
                SurvivorHazardField.Ring(center, ringStart, ringEnd, ringSeconds, 0.8f, damage, VoidColor);
                if (IsInstanceValid(this))
                    Finish(3f);
            });
        }

        private void Shoot(Vector2 velocity, float turnRate, float lifetime)
        {
            SurvivorEnemyProjectileField.Spawn(GlobalPosition, velocity, ScaledDamage(shotDamage), 11f, VoidColor, lifetime, turnRate);
        }
    }
}
