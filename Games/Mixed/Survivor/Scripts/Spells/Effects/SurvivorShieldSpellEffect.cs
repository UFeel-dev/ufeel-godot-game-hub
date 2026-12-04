using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorShieldSpellEffect : SurvivorSpellEffect
    {
        [Export(PropertyHint.Range, "1,20,1,or_greater")] private int absorbedDamage = 3;
        [Export(PropertyHint.Range, "0.1,60,0.1,or_greater")] private float duration = 8f;

        public override bool DealsDamage => false;

        public override string? ValidationError()
        {
            return absorbedDamage > 0 && SurvivorValidation.IsPositive(duration)
                ? null
                : "shield effect needs positive absorbed damage and duration";
        }

        public override bool Cast(SurvivorSpellContext context)
        {
            context.Caster.Buffs.GrantShield(Mathf.RoundToInt(absorbedDamage * context.EffectMultiplier), duration * context.EffectMultiplier);
            return true;
        }
    }
}
