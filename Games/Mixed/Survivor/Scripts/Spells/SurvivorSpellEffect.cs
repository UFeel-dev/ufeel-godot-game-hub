using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public abstract partial class SurvivorSpellEffect : Resource
    {
        public virtual bool DealsDamage => true;

        public virtual string? ValidationError() => null;

        public abstract bool Cast(SurvivorSpellContext context);
    }
}
