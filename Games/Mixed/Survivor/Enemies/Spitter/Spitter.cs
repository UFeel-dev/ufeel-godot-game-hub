using Godot;

namespace GameHub.Survivor
{
    public partial class Spitter : SurvivorEnemyBase
    {
        private static readonly Color ShotColor = new(0.75f, 1f, 0.3f);

        [Export] private Node2D body = null!;
        [Export] private float speed = 75f;
        [Export] private float preferredMinimum = 300f;
        [Export] private float preferredMaximum = 420f;
        [Export] private float attackInterval = 2.6f;
        [Export] private float warning = 0.6f;
        [Export] private float shotSpeed = 260f;
        [Export] private float shotRadius = 9f;
        [Export] private float shotRange = 520f;
        [Export] private int shotDamage = 1;

        private float cooldown;
        private bool aiming;

        protected override bool ValidateArchetypeConfiguration()
        {
            return body != null && speed > 0f && preferredMaximum > preferredMinimum && attackInterval > warning &&
                   warning >= SurvivorTelegraphField.MinimumWarning && shotSpeed > 0f && shotRadius > 0f && shotRange > 0f && shotDamage > 0;
        }

        protected override void OnSpawned()
        {
            cooldown = (float)GD.RandRange(0.5, attackInterval);
        }

        protected override Vector2 Steer(float deltaTime)
        {
            Vector2 toTarget = Target.GlobalPosition - GlobalPosition;
            body.Rotation = toTarget.Angle();
            if (aiming)
                return Vector2.Zero;

            cooldown -= deltaTime;
            if (cooldown <= 0f && !Statuses.BlocksAttacks && toTarget.LengthSquared() < shotRange * shotRange)
            {
                Aim(toTarget.Normalized());
                return Vector2.Zero;
            }

            return KeepRange(preferredMinimum, preferredMaximum, speed);
        }

        private void Aim(Vector2 direction)
        {
            aiming = true;
            Vector2 from = GlobalPosition;
            SurvivorTelegraphField.Line(from, from + (direction * shotRange), shotRadius * 2f, warning, ShotColor, () => Fire(from, direction));
        }

        private void Fire(Vector2 from, Vector2 direction)
        {
            if (!IsInstanceValid(this) || !IsAlive)
                return;

            aiming = false;
            cooldown = attackInterval;
            SurvivorSounds.PlayAt(SurvivorSound.EnemyShot, from);
            SurvivorEnemyProjectileField.Spawn(from, direction * shotSpeed, ScaledDamage(shotDamage), shotRadius, ShotColor, shotRange / shotSpeed);
        }
    }
}
