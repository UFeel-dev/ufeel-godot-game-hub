using Godot;

namespace GameHub.Survivor
{
    /// <summary>Moves the player along a straight line, then optionally leaves a trail and lands with a strike.</summary>
    public partial class SurvivorDashMotion : Node
    {
        private SurvivorSpellContext context = null!;
        private Vector2 velocity;
        private float timeLeft;
        private SurvivorZoneSpellEffect? trail;
        private float trailSpacing;
        private SurvivorStrikeSpellEffect? landingStrike;
        private float distanceSinceTrail;

        public static bool TryStart(
            SurvivorSpellContext context,
            Vector2 displacement,
            float duration,
            SurvivorZoneSpellEffect? trail = null,
            float trailSpacing = 0f,
            SurvivorStrikeSpellEffect? landingStrike = null)
        {
            if (!context.Caster.TryBeginMovementOverride())
                return false;

            SurvivorDashMotion motion = new()
            {
                context = context,
                velocity = displacement / duration,
                timeLeft = duration,
                trail = trail,
                trailSpacing = trailSpacing,
                landingStrike = landingStrike,
            };
            context.AddRunEntity(motion);
            return true;
        }

        public override void _PhysicsProcess(double delta)
        {
            if (context.IsPaused)
                return;

            SurvivorPlayerController caster = context.Caster;
            Vector2 start = caster.GlobalPosition;
            caster.MoveOverridden(velocity);
            LeaveTrail(start.DistanceTo(caster.GlobalPosition));

            timeLeft -= (float)delta;
            if (timeLeft > 0f)
                return;

            landingStrike?.Spawn(context, caster.GlobalPosition, velocity.Normalized(), 0f);
            QueueFree();
        }

        public override void _ExitTree()
        {
            context.Caster.EndMovementOverride();
        }

        private void LeaveTrail(float travelled)
        {
            if (trail == null)
                return;

            distanceSinceTrail += travelled;
            while (distanceSinceTrail >= trailSpacing)
            {
                distanceSinceTrail -= trailSpacing;
                trail.Spawn(context, context.Caster.GlobalPosition);
            }
        }
    }
}
