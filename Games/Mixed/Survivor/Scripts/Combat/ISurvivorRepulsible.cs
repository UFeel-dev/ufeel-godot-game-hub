using Godot;

namespace GameHub.Survivor
{
    public interface ISurvivorRepulsible
    {
        void RepulseFrom(Vector2 origin, float strength);
    }
}
