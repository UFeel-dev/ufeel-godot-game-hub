using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorProjectileSpeedUpgradeEffect : SurvivorUpgradeEffect
    {
        [Export(PropertyHint.Range, "0.05,1,0.05,or_greater")]
        private float increase = 0.15f;

        public override bool CanApply(SurvivorUpgradeContext context)
        {
            return context.SpellController.CanIncreaseProjectileSpeed(increase);
        }

        public override string? ValidationError()
        {
            return float.IsFinite(increase) && increase > 0f
                ? null
                : "projectile speed increase must be finite and positive";
        }

        public override void Apply(SurvivorUpgradeContext context)
        {
            context.SpellController.IncreaseProjectileSpeed(increase);
        }
    }
}
