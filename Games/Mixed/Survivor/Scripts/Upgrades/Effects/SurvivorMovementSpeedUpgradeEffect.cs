using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorMovementSpeedUpgradeEffect : SurvivorUpgradeEffect
    {
        [Export(PropertyHint.Range, "1,200,1,or_greater")]
        private float speedIncrease = 24f;

        public override bool CanApply(SurvivorUpgradeContext context)
        {
            return context.Player.CanIncreaseRunMoveSpeed(speedIncrease);
        }

        public override string? ValidationError()
        {
            return float.IsFinite(speedIncrease) && speedIncrease > 0f
                ? null
                : "movement speed increase must be finite and positive";
        }

        public override void Apply(SurvivorUpgradeContext context)
        {
            context.Player.IncreaseRunMoveSpeed(speedIncrease);
        }
    }
}
