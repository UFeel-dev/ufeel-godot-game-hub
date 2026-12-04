using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public abstract partial class SurvivorHitEffect : Resource
    {
        public virtual string? ValidationError() => null;

        public abstract void Apply(SurvivorHitInfo hit);
    }
}
