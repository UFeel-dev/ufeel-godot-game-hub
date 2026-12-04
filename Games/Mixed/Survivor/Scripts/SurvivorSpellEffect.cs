using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public abstract partial class SurvivorSpellEffect : Resource
    {
        public abstract bool Cast(SurvivorPlayerController caster);
    }
}
