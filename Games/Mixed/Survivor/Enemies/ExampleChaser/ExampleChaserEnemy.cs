using Godot;

namespace GameHub.Survivor
{
    public partial class ExampleChaserEnemy : SurvivorEnemyBase
    {
        [Export] private float speed = 90f;

        protected override bool ValidateArchetypeConfiguration()
        {
            return float.IsFinite(speed) && speed > 0f;
        }

        protected override Vector2 Steer(float deltaTime)
        {
            Vector2 direction = Target.GlobalPosition - GlobalPosition;
            return direction.LengthSquared() < 1f ? Vector2.Zero : direction.Normalized() * speed;
        }
    }
}
