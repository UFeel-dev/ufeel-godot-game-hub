using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public abstract partial class SurvivorUpgradeEffect : Resource
    {
        public virtual string? SpellId => null;

        public virtual bool CanApply(SurvivorUpgradeContext context) => true;

        public virtual string? ValidationError() => null;

        public abstract void Apply(SurvivorUpgradeContext context);
    }
}
