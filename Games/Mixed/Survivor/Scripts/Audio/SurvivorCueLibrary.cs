using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorCueLibrary : Resource
    {
        [Export] public Godot.Collections.Array<SurvivorCue> Cues { get; private set; } = new();
    }
}
