using Godot;

namespace GameHub.Survivor
{
    /// <summary>Moves the player along a straight line, leaving after-images and optionally a trail.</summary>
    public partial class SurvivorDashMotion : Node
    {
        private const float AfterimageSpacing = 22f;

        private SurvivorSpellContext context = null!;
        private Vector2 velocity;
        private float timeLeft;
        private SurvivorZoneSpellEffect? trail;
        private float trailSpacing;
        private Color afterimageColor;
        private float distanceSinceTrail;
        private float distanceSinceAfterimage;

        public static bool TryStart(
            SurvivorSpellContext context,
            Vector2 displacement,
            float duration,
            Color afterimageColor,
            SurvivorZoneSpellEffect? trail = null,
            float trailSpacing = 0f)
        {
            if (!context.Caster.TryBeginMovementOverride())
                return false;

            SurvivorDashMotion motion = new()
            {
                context = context,
                velocity = displacement / duration,
                timeLeft = duration,
                afterimageColor = afterimageColor,
                trail = trail,
                trailSpacing = trailSpacing,
            };
            context.AddRunEntity(motion);
            return true;
        }

        public override void _PhysicsProcess(double delta)
        {
            SurvivorPlayerController caster = context.Caster;
            Vector2 start = caster.GlobalPosition;
            caster.MoveOverridden(velocity);
            float travelled = start.DistanceTo(caster.GlobalPosition);
            LeaveAfterimages(travelled);
            LeaveTrail(travelled);

            timeLeft -= (float)delta;
            if (timeLeft <= 0f)
                QueueFree();
        }

        public override void _ExitTree()
        {
            context.Caster.EndMovementOverride();
        }

        private void LeaveAfterimages(float travelled)
        {
            distanceSinceAfterimage += travelled;
            if (distanceSinceAfterimage < AfterimageSpacing)
                return;

            distanceSinceAfterimage = 0f;
            SurvivorAfterimage.Spawn(context.Caster.GetParent(), context.Caster.GlobalPosition, afterimageColor);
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
