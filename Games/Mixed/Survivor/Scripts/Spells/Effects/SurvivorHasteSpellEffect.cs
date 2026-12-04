using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorHasteSpellEffect : SurvivorSpellEffect
    {
        [Export(PropertyHint.Range, "0.1,60,0.1,or_greater")] private float duration = 5f;
        [Export(PropertyHint.Range, "1,3,0.05,or_greater")] private float moveSpeedMultiplier = 1.5f;
        [Export(PropertyHint.Range, "1,3,0.05,or_greater")] private float cooldownRateMultiplier = 1.5f;

        public override bool DealsDamage => false;

        public override string? ValidationError()
        {
            return SurvivorValidation.IsPositive(duration) &&
                   float.IsFinite(moveSpeedMultiplier) && moveSpeedMultiplier >= 1f &&
                   float.IsFinite(cooldownRateMultiplier) && cooldownRateMultiplier >= 1f
                ? null
                : "haste effect needs a positive duration and multipliers of at least one";
        }

        public override bool Cast(SurvivorSpellContext context)
        {
            context.Caster.Buffs.GrantHaste(duration * context.EffectMultiplier, moveSpeedMultiplier, cooldownRateMultiplier);
            return true;
        }
    }
}
