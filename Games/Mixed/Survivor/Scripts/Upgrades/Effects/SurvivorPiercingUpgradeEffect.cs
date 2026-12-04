using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorPiercingUpgradeEffect : SurvivorUpgradeEffect
    {
        [Export(PropertyHint.Range, "1,5,1,or_greater")]
        private int increase = 1;

        public override bool CanApply(SurvivorUpgradeContext context)
        {
            return context.SpellController.CanIncreasePiercing(increase);
        }

        public override string? ValidationError()
        {
            return increase > 0
                ? null
                : "projectile piercing increase must be positive";
        }

        public override void Apply(SurvivorUpgradeContext context)
        {
            context.SpellController.IncreasePiercing(increase);
        }
    }
}
