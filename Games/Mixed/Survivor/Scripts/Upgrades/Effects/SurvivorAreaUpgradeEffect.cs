using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorAreaUpgradeEffect : SurvivorUpgradeEffect
    {
        [Export(PropertyHint.Range, "0.05,1,0.05,or_greater")]
        private float increase = 0.15f;

        public override bool CanApply(SurvivorUpgradeContext context)
        {
            return context.SpellController.CanIncreaseArea(increase);
        }

        public override string? ValidationError()
        {
            return float.IsFinite(increase) && increase > 0f
                ? null
                : "spell area increase must be finite and positive";
        }

        public override void Apply(SurvivorUpgradeContext context)
        {
            context.SpellController.IncreaseArea(increase);
        }
    }
}
