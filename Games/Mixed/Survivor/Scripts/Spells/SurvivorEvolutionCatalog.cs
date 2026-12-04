using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorEvolutionCatalog : Resource
    {
        [Export] public Godot.Collections.Array<SurvivorEvolutionDefinition> Evolutions { get; private set; } = new();
    }
}
