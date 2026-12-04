using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public abstract partial class SurvivorStatus : Resource
    {
        [Export(PropertyHint.Range, "0.1,60,0.1,or_greater")]
        public float Duration { get; set; } = 3f;

        [Export] public Color Tint { get; set; } = Colors.White;

        public virtual float MoveSpeedMultiplier => 1f;

        public virtual float DamageTakenMultiplier => 1f;

        public virtual int ArmorReduction => 0;

        public virtual bool BlocksRegeneration => false;

        public virtual bool BlocksAttacks => false;

        public virtual SurvivorEnemyTarget? TargetOverride => null;

        public virtual float TickInterval => 0f;

        public virtual string? ValidationError()
        {
            return float.IsFinite(Duration) && Duration > 0f ? null : "status duration must be finite and positive";
        }

        public virtual void OnTick(SurvivorEnemyBase target)
        {
        }
    }
}
