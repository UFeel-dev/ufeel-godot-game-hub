using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorOrbAttractionUpgradeEffect : SurvivorUpgradeEffect
    {
        [Export(PropertyHint.Range, "0.05,1,0.05,or_greater")]
        private float increase = 0.2f;

        public override bool CanApply(SurvivorUpgradeContext context)
        {
            return context.GameManager.CanIncreaseOrbAttraction(increase);
        }

        public override string? ValidationError()
        {
            return float.IsFinite(increase) && increase > 0f
                ? null
                : "orb attraction increase must be finite and positive";
        }

        public override void Apply(SurvivorUpgradeContext context)
        {
            context.GameManager.IncreaseOrbAttraction(increase);
        }
    }
}
