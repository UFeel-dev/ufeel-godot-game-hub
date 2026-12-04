using Godot;

namespace GameHub.Survivor
{
    public partial class ShieldBearer : SurvivorEnemyBase
    {
        [Export] private Node2D body = null!;
        [Export] private float speed = 70f;
        [Export] private float turnRate = 2.2f;
        [Export] private float shieldArc = 2.1f;
        [Export] private float blockedShare = 0.2f;

        private float facing;

        protected override bool ValidateArchetypeConfiguration()
        {
            return body != null && speed > 0f && turnRate > 0f && shieldArc > 0f && blockedShare is >= 0f and <= 1f;
        }

        protected override void OnSpawned()
        {
            facing = (Target.GlobalPosition - GlobalPosition).Angle();
            body.Rotation = facing;
        }

        protected override Vector2 Steer(float deltaTime)
        {
            Vector2 toTarget = Target.GlobalPosition - GlobalPosition;
            facing = Mathf.RotateToward(facing, toTarget.Angle(), turnRate * deltaTime);
            body.Rotation = facing;
            return toTarget.LengthSquared() < 1f ? Vector2.Zero : Vector2.FromAngle(facing) * speed;
        }

        protected override int ModifyIncomingDamage(int damage, Vector2? origin)
        {
            if (origin is not Vector2 from || from.DistanceSquaredTo(GlobalPosition) < 1f)
                return damage;

            float offset = Mathf.Abs(Mathf.AngleDifference(facing, (from - GlobalPosition).Angle()));
            if (offset > shieldArc / 2f)
                return damage;

            SurvivorSounds.PlayAt(SurvivorSound.ShieldBlock, GlobalPosition);
            return Mathf.RoundToInt(damage * blockedShare);
        }
    }
}
