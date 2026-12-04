using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorVitalityUpgradeEffect : SurvivorUpgradeEffect
    {
        [Export(PropertyHint.Range, "1,20,1,or_greater")]
        private int healthIncrease = 1;

        public override string? ValidationError()
        {
            return healthIncrease > 0 ? null : "health increase must be positive";
        }

        public override void Apply(SurvivorUpgradeContext context)
        {
            context.Health.IncreaseMaxHealth(healthIncrease);
        }
    }
}
