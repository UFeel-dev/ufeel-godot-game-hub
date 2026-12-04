using Godot;

namespace GameHub.Survivor
{
    public partial class OrbThief : SurvivorEnemyBase
    {
        [Export] private Node2D sack = null!;
        [Export] private float speed = 140f;
        [Export] private float fleeSpeed = 115f;
        [Export] private float searchRadius = 600f;
        [Export] private float grabRadius = 26f;
        [Export] private int carryLimit = 30;

        protected override bool ValidateArchetypeConfiguration()
        {
            return sack != null && speed > 0f && fleeSpeed > 0f && searchRadius > 0f && grabRadius > 0f && carryLimit > 0;
        }

        protected override Vector2 Steer(float deltaTime)
        {
            sack.Scale = Vector2.One * Mathf.Min(2f, 0.6f + (BonusExperience * 0.05f));
            Vector2 awayFromPlayer = GlobalPosition - Target.GlobalPosition;
            if (BonusExperience < carryLimit && SurvivorOrbField.Current is SurvivorOrbField field &&
                field.TryFindNearest(GlobalPosition, searchRadius, out Vector2 orb))
            {
                Vector2 toOrb = orb - GlobalPosition;
                if (toOrb.LengthSquared() <= grabRadius * grabRadius)
                {
                    BonusExperience += field.TakeNear(GlobalPosition, grabRadius);
                    return Vector2.Zero;
                }

                return toOrb.Normalized() * speed;
            }

            if (BonusExperience > 0)
                return awayFromPlayer.LengthSquared() < 1f ? Vector2.Right * fleeSpeed : awayFromPlayer.Normalized() * fleeSpeed;

            return awayFromPlayer.LengthSquared() < 1f ? Vector2.Zero : -awayFromPlayer.Normalized() * speed * 0.6f;
        }
    }
}
