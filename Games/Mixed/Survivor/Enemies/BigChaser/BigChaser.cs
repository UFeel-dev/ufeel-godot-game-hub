using Godot;

namespace GameHub.Survivor
{
    public partial class BigChaser : SurvivorEnemyBase
    {
        [Export] private float speed = 90f;
        [Export] public SurvivorEnemyDefinition Enemy;
        [Export] private float elapsedTime = 0;
        private const float MinionDistance = 50f;

        private readonly RandomNumberGenerator random = new();

        protected override bool ValidateArchetypeConfiguration()
        {
            return float.IsFinite(speed) && speed > 0f;
        }

        protected override Vector2 Steer(float deltaTime)
        {
            Vector2 direction = Target.GlobalPosition - GlobalPosition;

            elapsedTime += (float)deltaTime;
            if (elapsedTime >= 10)
            {
                Vector2 offset = Vector2.FromAngle(random.RandfRange(0f, Mathf.Tau)) * MinionDistance;
                Manager?.SpawnDirector.TrySpawnMinion(Enemy, GlobalPosition + offset);
                elapsedTime = 0;
            }
            return direction.LengthSquared() < 1f ? Vector2.Zero : direction.Normalized() * speed;
        }
    }
}
