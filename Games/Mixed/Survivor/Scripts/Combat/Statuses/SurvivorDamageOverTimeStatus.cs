using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorDamageOverTimeStatus : SurvivorStatus
    {
        [Export(PropertyHint.Range, "0.1,10,0.05,or_greater")] private float tickInterval = 1f;
        [Export(PropertyHint.Range, "1,100,1,or_greater")] private int damage = 1;
        [Export(PropertyHint.Range, "1,100,1,or_greater")] private int damageWhileMoving = 1;
        [Export] private bool blocksRegeneration;

        public override float TickInterval => tickInterval;

        public override bool BlocksRegeneration => blocksRegeneration;

        public override bool DealsDamage => true;

        public override string? ValidationError()
        {
            if (!SurvivorValidation.IsPositive(tickInterval) || damage <= 0 || damageWhileMoving < damage)
                return "damage over time needs a positive tick interval and damage, and moving damage at least as high";

            return base.ValidationError();
        }

        public override void OnTick(SurvivorEnemyBase target, int stacks, float damageMultiplier, string? source)
        {
            int baseDamage = target.IsMoving ? damageWhileMoving : damage;
            target.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(baseDamage * stacks * damageMultiplier)), sound: null, source: source);
        }
    }
}
