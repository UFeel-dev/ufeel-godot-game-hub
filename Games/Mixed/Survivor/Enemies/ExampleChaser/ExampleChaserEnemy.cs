using Godot;

namespace GameHub.Survivor
{
    public partial class ExampleChaserEnemy : SurvivorEnemyBase
    {
        [Export] private float speed = 90f;
        [Export] private float damageInterval = 1f;

        private float damageCooldown;

        protected override bool ValidateArchetypeConfiguration()
        {
            return float.IsFinite(speed) && speed > 0f &&
                   float.IsFinite(damageInterval) && damageInterval > 0f;
        }

        public override void _PhysicsProcess(double delta)
        {
            if (!CanAct)
                return;

            Vector2 direction = Target!.GlobalPosition - GlobalPosition;
            Vector2 desiredVelocity = direction.LengthSquared() < 1f ? Vector2.Zero : direction.Normalized() * speed;
            MoveWithRepulsion(desiredVelocity, (float)delta);
            ResolveContactDamage((float)delta, ref damageCooldown, damageInterval);
        }
    }
}
