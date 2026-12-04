using Godot;

namespace GameHub.Survivor
{
    public partial class Slime : SurvivorEnemyBase
    {
        [Export] private Node2D body = null!;
        [Export] private SurvivorEnemyDefinition? splitInto;
        [Export] private int splitCount = 2;
        [Export] private float speed = 60f;
        [Export] private float splitDistance = 30f;

        private float wobble;

        protected override bool ValidateArchetypeConfiguration()
        {
            return body != null && speed > 0f && splitCount >= 0 && splitDistance >= 0f;
        }

        protected override void OnSpawned()
        {
            wobble = (float)GD.RandRange(0.0, Mathf.Tau);
        }

        protected override Vector2 Steer(float deltaTime)
        {
            wobble += deltaTime * 6f;
            float squash = Mathf.Sin(wobble) * 0.1f;
            body.Scale = new Vector2(1f + squash, 1f - squash);
            Vector2 toTarget = Target.GlobalPosition - GlobalPosition;
            return toTarget.LengthSquared() < 1f ? Vector2.Zero : toTarget.Normalized() * speed * (0.7f + (0.3f * Mathf.Abs(Mathf.Sin(wobble * 0.5f))));
        }

        protected override void OnDeath()
        {
            if (splitInto == null || Manager == null)
                return;

            float start = (float)GD.RandRange(0.0, Mathf.Tau);
            for (int i = 0; i < splitCount; i++)
            {
                Vector2 direction = Vector2.FromAngle(start + (Mathf.Tau * i / splitCount));
                Manager.SpawnDirector.SpawnAtDeferred(splitInto, GlobalPosition + (direction * 4f), GlobalPosition + (direction * splitDistance * 3f));
            }
        }
    }
}
