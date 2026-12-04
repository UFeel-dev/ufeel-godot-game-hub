using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorCooldownUpgradeEffect : SurvivorUpgradeEffect
    {
        [Export(PropertyHint.Range, "0.01,0.5,0.01")]
        private float reduction = 0.1f;

        public override bool CanApply(SurvivorUpgradeContext context)
        {
            return context.SpellController.CooldownMultiplier > 0.5f;
        }

        public override string? ValidationError()
        {
            return float.IsFinite(reduction) && reduction > 0f && reduction < 1f
                ? null
                : "cooldown reduction must be finite and between zero and one";
        }

        public override void Apply(SurvivorUpgradeContext context)
        {
            context.SpellController.ReduceCooldowns(reduction);
        }
    }
}
