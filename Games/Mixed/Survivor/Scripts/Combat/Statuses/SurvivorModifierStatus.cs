using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorModifierStatus : SurvivorStatus
    {
        [Export(PropertyHint.Range, "0,5,0.05,or_greater")] private float moveSpeedMultiplier = 1f;
        [Export(PropertyHint.Range, "0.1,5,0.05,or_greater")] private float damageTakenMultiplier = 1f;
        [Export(PropertyHint.Range, "0,20,1,or_greater")] private int armorReduction;
        [Export] private bool blocksAttacks;

        public override float MoveSpeedMultiplier => moveSpeedMultiplier;

        public override float DamageTakenMultiplier => damageTakenMultiplier;

        public override int ArmorReduction => armorReduction;

        public override bool BlocksAttacks => blocksAttacks;

        public override string? ValidationError()
        {
            if (!float.IsFinite(moveSpeedMultiplier) || moveSpeedMultiplier < 0f ||
                !float.IsFinite(damageTakenMultiplier) || damageTakenMultiplier <= 0f ||
                armorReduction < 0)
            {
                return "modifier needs a non-negative speed multiplier and armor reduction, and a positive damage multiplier";
            }

            return base.ValidationError();
        }
    }
}
