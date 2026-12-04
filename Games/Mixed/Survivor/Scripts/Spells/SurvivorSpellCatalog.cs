using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorSpellCatalog : Resource
    {
        [Export] public Godot.Collections.Array<SurvivorSpellDefinition> Spells { get; private set; } = new();
    }
}
