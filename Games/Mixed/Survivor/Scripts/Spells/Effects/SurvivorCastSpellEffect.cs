using System;
using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorCastSpellEffect : SurvivorSpellEffect
    {
        [Export] private SurvivorSpellDefinition? spell;
        [Export(PropertyHint.Range, "0.1,20,0.05")] private float damageMultiplier = 1f;
        [Export(PropertyHint.Range, "0.1,5,0.05")] private float areaMultiplier = 1f;

        public override bool DealsDamage => spell?.Effect?.DealsDamage == true;

        public override string? ValidationError()
        {
            if (spell?.Effect == null || !SurvivorValidation.IsPositive(damageMultiplier) || !SurvivorValidation.IsPositive(areaMultiplier))
                return "cast spell effect needs a spell with an effect and positive multipliers";

            return spell.Effect.ValidationError();
        }

        public override bool Cast(SurvivorSpellContext context)
        {
            SurvivorSound? impact = Enum.TryParse(spell!.ImpactCue, out SurvivorSound sound) ? sound : null;
            return spell.Effect!.Cast(context.Scaled(damageMultiplier, areaMultiplier, impact));
        }
    }
}
