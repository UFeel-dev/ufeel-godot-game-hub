using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorEvolutionUpgradeEffect : SurvivorUpgradeEffect
    {
        private const float EvolutionWeight = 30f;

        [Export] private string evolvedId = string.Empty;

        public override string? SpellId => evolvedId;

        public static SurvivorUpgradeDefinition CreateDefinition(SurvivorEvolutionDefinition evolution)
        {
            SurvivorSpellDefinition evolved = evolution.Evolved!;
            SurvivorSpellDefinition first = evolution.FirstSpell!;
            SurvivorSpellDefinition second = evolution.SecondSpell!;
            string Name(SurvivorSpellDefinition spell, bool french) =>
                french && !string.IsNullOrWhiteSpace(spell.FrenchDisplayName) ? spell.FrenchDisplayName : spell.DisplayName;

            return new SurvivorUpgradeDefinition
            {
                Id = $"evolve_{evolved.Id}",
                DisplayName = evolved.DisplayName,
                FrenchDisplayName = Name(evolved, true),
                Description = $"Evolution of {first.DisplayName} and {second.DisplayName}. Say both names to cast it. Both spells stay castable.",
                FrenchDescription = $"Évolution de {Name(first, true)} et {Name(second, true)}. Dites les deux noms pour le lancer. Les deux sorts restent utilisables.",
                Rarity = SurvivorUpgradeRarity.Legendary,
                ChoiceWeight = EvolutionWeight,
                MaximumStacks = 1,
                Effect = new SurvivorEvolutionUpgradeEffect { evolvedId = evolved.Id },
            };
        }

        public override bool CanApply(SurvivorUpgradeContext context)
        {
            return context.SpellController.CanEvolve(evolvedId);
        }

        public override string? ValidationError()
        {
            return string.IsNullOrWhiteSpace(evolvedId) ? "evolution effect needs an evolved spell id" : null;
        }

        public override void Apply(SurvivorUpgradeContext context)
        {
            context.SpellController.UnlockSpell(evolvedId);
            SurvivorSounds.Play(SurvivorSound.Evolution);
        }
    }
}
