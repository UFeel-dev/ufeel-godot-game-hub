using Godot;

namespace GameHub.Survivor
{
    public partial class Bomber : SurvivorEnemyBase
    {
        private static readonly Color BlastColor = new(1f, 0.45f, 0.15f);
        private static readonly Color LitColor = new(1.8f, 0.7f, 0.5f);

        [Export] private float speed = 125f;
        [Export] private float triggerDistance = 70f;
        [Export] private float fuse = 0.7f;
        [Export] private float blastRadius = 90f;
        [Export] private int blastDamage = 2;

        private bool lit;
        private float flicker;

        protected override bool ValidateArchetypeConfiguration()
        {
            return speed > 0f && triggerDistance > 0f && fuse >= SurvivorTelegraphField.MinimumWarning && blastRadius > 0f && blastDamage > 0;
        }

        protected override Vector2 Steer(float deltaTime)
        {
            if (lit)
            {
                flicker += deltaTime * 20f;
                Modulate = Mathf.Sin(flicker) > 0f ? LitColor : Colors.White;
                return Vector2.Zero;
            }

            Vector2 toTarget = Target.GlobalPosition - GlobalPosition;
            if (!Statuses.BlocksAttacks && toTarget.LengthSquared() < triggerDistance * triggerDistance)
            {
                Light();
                return Vector2.Zero;
            }

            return toTarget.LengthSquared() < 1f ? Vector2.Zero : toTarget.Normalized() * speed;
        }

        private void Light()
        {
            lit = true;
            Vector2 center = GlobalPosition;
            SurvivorTelegraphField.Circle(center, blastRadius, fuse, BlastColor, () => Explode(center));
        }

        private void Explode(Vector2 center)
        {
            if (!IsInstanceValid(this) || !IsAlive || Manager == null)
                return;

            SurvivorSounds.PlayAt(SurvivorSound.Explosion, center);
            SurvivorAreaAttack.Strike(Manager, center, blastRadius, ScaledDamage(blastDamage), BlastColor, true);
            Despawn();
        }
    }
}
