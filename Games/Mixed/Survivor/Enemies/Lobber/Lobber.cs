using Godot;

namespace GameHub.Survivor
{
    public partial class Lobber : SurvivorEnemyBase
    {
        private static readonly Color ShellColor = new(1f, 0.7f, 0.25f);

        [Export] private Node2D barrel = null!;
        [Export] private float speed = 55f;
        [Export] private float preferredMinimum = 340f;
        [Export] private float preferredMaximum = 440f;
        [Export] private float lobInterval = 3f;
        [Export] private float lobRange = 620f;
        [Export] private float warning = 1f;
        [Export] private float blastRadius = 70f;
        [Export] private int blastDamage = 1;

        private float cooldown;

        protected override bool ValidateArchetypeConfiguration()
        {
            return barrel != null && speed > 0f && preferredMaximum > preferredMinimum && lobInterval > 0f && lobRange > 0f &&
                   warning >= SurvivorTelegraphField.MinimumWarning && blastRadius > 0f && blastDamage > 0;
        }

        protected override void OnSpawned()
        {
            cooldown = (float)GD.RandRange(1.0, lobInterval);
        }

        protected override Vector2 Steer(float deltaTime)
        {
            Vector2 toTarget = Target.GlobalPosition - GlobalPosition;
            barrel.Rotation = toTarget.Angle();
            cooldown -= deltaTime;
            if (cooldown <= 0f && !Statuses.BlocksAttacks && Manager != null && toTarget.LengthSquared() < lobRange * lobRange)
            {
                cooldown = lobInterval;
                Lob(Manager, Target.GlobalPosition);
            }

            return KeepRange(preferredMinimum, preferredMaximum, speed);
        }

        private void Lob(SurvivorGameManager manager, Vector2 target)
        {
            int damage = ScaledDamage(blastDamage);
            float radius = blastRadius;
            SurvivorSounds.PlayAt(SurvivorSound.Lob, GlobalPosition);
            SurvivorTelegraphField.Circle(target, radius, warning, ShellColor, () =>
            {
                SurvivorSounds.PlayAt(SurvivorSound.ImpactQuake, target);
                SurvivorAreaAttack.Strike(manager, target, radius, damage, ShellColor, false);
            });
        }
    }
}
