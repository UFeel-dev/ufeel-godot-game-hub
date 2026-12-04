using Godot;

namespace GameHub.Survivor
{
    public partial class Bat : SurvivorEnemyBase
    {
        [Export] private Node2D body = null!;
        [Export] private float speed = 165f;
        [Export] private float weave = 0.6f;
        [Export] private float weaveFrequency = 5f;

        private float phase;

        protected override bool ValidateArchetypeConfiguration()
        {
            return body != null && speed > 0f && weave >= 0f && weaveFrequency > 0f;
        }

        protected override void OnSpawned()
        {
            phase = (float)GD.RandRange(0.0, Mathf.Tau);
        }

        protected override Vector2 Steer(float deltaTime)
        {
            phase += deltaTime * weaveFrequency;
            body.Scale = new Vector2(1f, 0.55f + (0.45f * Mathf.Abs(Mathf.Sin(phase * 2.5f))));
            Vector2 toTarget = Target.GlobalPosition - GlobalPosition;
            if (toTarget.LengthSquared() < 1f)
                return Vector2.Zero;

            Vector2 direction = toTarget.Normalized();
            body.Rotation = direction.Angle() + (Mathf.Pi / 2f);
            return (direction + (direction.Orthogonal() * Mathf.Sin(phase) * weave)).Normalized() * speed;
        }
    }
}
