using Godot;

namespace GameHub.Survivor
{
    /// <summary>Hooks the nearest enemy in range, then pulls the caster to it or pulls it to the caster.</summary>
    [GlobalClass]
    public partial class SurvivorGrappleSpellEffect : SurvivorSpellEffect
    {
        [Export] private SurvivorGrappleMode mode = SurvivorGrappleMode.PullCaster;
        [Export(PropertyHint.Range, "1,2000,1,or_greater")] private float range = 420f;
        [Export(PropertyHint.Range, "0,500,1,or_greater")] private float stopDistance = 40f;
        [Export(PropertyHint.Range, "0.05,3,0.01,or_greater")] private float pullDuration = 0.25f;
        [Export] private SurvivorHit? hit;
        [Export] private Color ropeColor = new(0.85f, 0.75f, 0.55f, 1f);

        public override bool DealsDamage => hit?.DealsDamage == true;

        public override string? ValidationError()
        {
            if (!SurvivorValidation.IsPositive(range) ||
                !SurvivorValidation.IsNonNegative(stopDistance) ||
                !SurvivorValidation.IsPositive(pullDuration))
            {
                return "grapple effect needs a positive range and pull duration, and a non-negative stop distance";
            }

            return hit?.ValidationError();
        }

        public override bool Cast(SurvivorSpellContext context)
        {
            Vector2 origin = context.Caster.GlobalPosition;
            SurvivorEnemyBase? target = context.FindNearestEnemy(range * context.EffectMultiplier);
            if (target == null)
                return false;

            Vector2 toTarget = target.GlobalPosition - origin;
            float pullDistance = toTarget.Length() - stopDistance;
            if (pullDistance > 0f && !Pull(context, target, toTarget, pullDistance))
                return false;

            SurvivorBeam.Spawn(context, new[] { origin, target.GlobalPosition }, ropeColor, jagged: false);
            hit?.Apply(context, target, origin);
            return true;
        }

        private bool Pull(SurvivorSpellContext context, SurvivorEnemyBase target, Vector2 toTarget, float pullDistance)
        {
            if (mode == SurvivorGrappleMode.PullCaster)
                return SurvivorDashMotion.TryStart(context, toTarget.Normalized() * pullDistance, pullDuration, ropeColor);

            target.LaunchToward(target.GlobalPosition - (toTarget.Normalized() * pullDistance));
            return true;
        }
    }
}
