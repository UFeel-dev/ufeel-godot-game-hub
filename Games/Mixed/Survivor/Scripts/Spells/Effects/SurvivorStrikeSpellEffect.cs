using Godot;

namespace GameHub.Survivor
{
    /// <summary>Spawns a strike scene on the caster, facing the nearest enemy in auto-aim range or else the look direction. Without a hit, the strike is only visual.</summary>
    [GlobalClass]
    public partial class SurvivorStrikeSpellEffect : SurvivorSpellEffect
    {
        [Export] private PackedScene? strikeScene;
        [Export] private bool followCaster;
        [Export(PropertyHint.Range, "0,3000,1,or_greater")] private float autoAimRange;
        [Export(PropertyHint.Range, "0,5,0.05,or_greater")] private float windup;
        [Export(PropertyHint.Range, "0.05,5,0.05,or_greater")] private float activeDuration = 0.15f;
        [Export(PropertyHint.Range, "0.05,1,0.05")] private float startScale = 1f;
        [Export] private SurvivorHit? hit;

        public override bool DealsDamage => hit?.DealsDamage == true;

        public override string? ValidationError()
        {
            if (strikeScene == null)
                return "strike effect needs a strike scene";

            if (!SurvivorValidation.IsNonNegative(autoAimRange) ||
                !SurvivorValidation.IsNonNegative(windup) ||
                !float.IsFinite(activeDuration) || activeDuration < SurvivorStrike.MinimumActiveDuration ||
                !SurvivorValidation.IsPositive(startScale) || startScale > 1f)
            {
                return $"strike effect needs a non-negative auto-aim range and windup, an active duration of at least {SurvivorStrike.MinimumActiveDuration}s, and a start scale in (0, 1]";
            }

            return hit?.ValidationError();
        }

        public override bool Cast(SurvivorSpellContext context)
        {
            return Spawn(context, context.Caster.GlobalPosition, context.AimDirection(autoAimRange), 0f);
        }

        public bool Spawn(SurvivorSpellContext context, Vector2 globalPosition, Vector2 direction, float delay)
        {
            SurvivorStrike? strike = SurvivorSpellContext.Instantiate<SurvivorStrike>(strikeScene!);
            if (strike == null)
                return false;

            strike.Initialize(context, hit, direction, delay + windup, activeDuration, startScale, followCaster);
            context.SpawnRunEntity(strike, globalPosition);
            return true;
        }
    }
}
