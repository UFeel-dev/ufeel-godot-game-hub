using Godot;

namespace GameHub.Survivor
{
    public partial class BigChaser : SurvivorEnemyBase
    {
        [Export] private float speed = 90f;
        [Export] public SurvivorEnemyDefinition enemy;
        [Export] private float elapsedTime = 0;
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
                Spawne(enemy);
                elapsedTime = 0;
            }
            return direction.LengthSquared() < 1f ? Vector2.Zero : direction.Normalized() * speed;
        }

        private void Spawne(SurvivorEnemyDefinition enemy)
        {
            Node enemyInstance = enemy.Scene!.Instantiate();
            if (enemyInstance is not SurvivorEnemyBase instance)
            {
                GD.PushError($"{nameof(SurvivorSpawnDirector)} enemy scenes must have a {nameof(SurvivorEnemyBase)} root.");
                enemyInstance.Free();
                return;
            }

            float angle = random.RandfRange(0f, Mathf.Tau);
            float distance = 50;
            instance.AddToGroup(SurvivorGameManager.EnemyGroup);
            instance.AddToGroup(SurvivorGameManager.RunEntityGroup);
            GetParent().AddChild(instance);
            instance.GlobalPosition = SurvivorArena.ClampInside(GlobalPosition + (Vector2.FromAngle(angle) * distance), 80f);
        }
    }
}
