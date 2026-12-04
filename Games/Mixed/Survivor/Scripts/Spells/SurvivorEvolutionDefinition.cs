using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorEvolutionDefinition : Resource
    {
        [Export] public SurvivorSpellDefinition? FirstSpell { get; set; }

        [Export] public SurvivorSpellDefinition? SecondSpell { get; set; }

        [Export] public SurvivorSpellDefinition? Evolved { get; set; }
    }
}
