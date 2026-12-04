using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public abstract partial class SurvivorStatus : Resource
    {
        [Export(PropertyHint.Range, "0.1,60,0.1,or_greater")]
        public float Duration { get; set; } = 3f;

        [Export] public Color Tint { get; set; } = Colors.White;

        [Export] public SurvivorStatusKind Kind { get; set; } = SurvivorStatusKind.Debuff;

        [Export(PropertyHint.Range, "1,20,1")]
        public int MaxStacks { get; set; } = 1;

        [Export(PropertyHint.Range, "0,20,1")]
        public int FreezeAtStacks { get; set; }

        [Export] public SurvivorStatus? FreezeStatus { get; set; }

        public virtual float MoveSpeedMultiplier => 1f;

        public virtual float DamageTakenMultiplier => 1f;

        public virtual int ArmorReduction => 0;

        public virtual bool BlocksRegeneration => false;

        public virtual bool BlocksAttacks => false;

        public virtual SurvivorEnemyTarget? TargetOverride => null;

        public virtual float TickInterval => 0f;

        public virtual bool DealsDamage => false;

        public virtual string? ValidationError()
        {
            if (!SurvivorValidation.IsPositive(Duration) || MaxStacks < 1 || FreezeAtStacks < 0)
                return "status duration must be finite and positive, with at least one stack";

            return FreezeAtStacks > 0 && FreezeStatus == null ? "a status that freezes needs a freeze status" : null;
        }

        public virtual void OnTick(SurvivorEnemyBase target, int stacks, float damageMultiplier, string? source)
        {
        }
    }
}
