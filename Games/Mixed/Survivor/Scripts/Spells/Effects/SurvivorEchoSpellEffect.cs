using Godot;

namespace GameHub.Survivor
{
    /// <summary>Casts the last spell again for free, with its damage scaled down.</summary>
    [GlobalClass]
    public partial class SurvivorEchoSpellEffect : SurvivorSpellEffect
    {
        [Export(PropertyHint.Range, "0.05,2,0.05,or_greater")] private float damageMultiplier = 0.5f;
        [Export] private Color burstColor = new(0.8f, 0.7f, 1f);

        public override string? ValidationError()
        {
            return SurvivorValidation.IsPositive(damageMultiplier) ? null : "echo effect needs a positive damage multiplier";
        }

        public override bool Cast(SurvivorSpellContext context)
        {
            if (!context.EchoLastSpell(damageMultiplier))
                return false;

            SurvivorBurst.Spawn(context.Caster.GetParent(), context.Caster.GlobalPosition, 90f, burstColor);
            return true;
        }
    }
}
