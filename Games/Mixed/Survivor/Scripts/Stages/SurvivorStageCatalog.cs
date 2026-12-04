using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorStageCatalog : Resource
    {
        [Export] public Godot.Collections.Array<SurvivorStageDefinition> Stages { get; private set; } = new();
    }
}
