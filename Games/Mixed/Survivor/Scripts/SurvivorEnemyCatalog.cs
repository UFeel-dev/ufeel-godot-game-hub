using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorEnemyCatalog : Resource
    {
        [Export] public Godot.Collections.Array<PackedScene> Enemies { get; private set; } = new();
    }
}
