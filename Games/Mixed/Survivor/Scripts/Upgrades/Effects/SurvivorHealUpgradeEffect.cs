using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorHealUpgradeEffect : SurvivorUpgradeEffect
    {
        [Export(PropertyHint.Range, "1,20,1,or_greater")] private int healing = 2;

        public override string? ValidationError()
        {
            return healing > 0 ? null : "healing must be positive";
        }

        public override void Apply(SurvivorUpgradeContext context)
        {
            context.Health.Heal(healing);
        }
    }
}
