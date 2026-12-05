using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorEnemyCatalog : Resource
    {
        [Export] public Godot.Collections.Array<SurvivorEnemyDefinition> Enemies { get; private set; } = new();

        [Export] public Godot.Collections.Array<SurvivorEnemyDefinition> Summoned { get; private set; } = new();
    }
}
