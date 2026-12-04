using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorSpellPowerUpgradeEffect : SurvivorUpgradeEffect
    {
        [Export(PropertyHint.Range, "1,100,1,or_greater")]
        private int damageIncrease = 1;

        public override string? ValidationError()
        {
            return damageIncrease > 0 ? null : "damage increase must be positive";
        }

        public override void Apply(SurvivorUpgradeContext context)
        {
            context.SpellController.IncreaseDamage(damageIncrease);
        }
    }
}
