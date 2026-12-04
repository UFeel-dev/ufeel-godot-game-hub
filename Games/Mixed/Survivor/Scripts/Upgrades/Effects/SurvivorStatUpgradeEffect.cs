using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorStatUpgradeEffect : SurvivorUpgradeEffect
    {
        [Export] private SurvivorStat stat;
        [Export(PropertyHint.Range, "0.01,5,0.01,or_greater")] private float amount = 0.1f;

        public override bool CanApply(SurvivorUpgradeContext context)
        {
            return context.Stats.CanIncrease(stat, amount);
        }

        public override string? ValidationError()
        {
            if (!SurvivorValidation.IsPositive(amount))
                return "stat increase must be finite and positive";

            return SurvivorRunStats.IsWhole(stat) && amount != Mathf.Round(amount)
                ? $"{stat} increases by whole steps"
                : null;
        }

        public override void Apply(SurvivorUpgradeContext context)
        {
            context.Stats.Increase(stat, amount);
        }
    }
}
