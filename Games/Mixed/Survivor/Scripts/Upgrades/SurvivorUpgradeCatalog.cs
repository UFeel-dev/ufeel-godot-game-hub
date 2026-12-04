using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorUpgradeCatalog : Resource
    {
        [Export]
        public Godot.Collections.Array<SurvivorUpgradeDefinition> Upgrades { get; private set; } = new();
    }
}
