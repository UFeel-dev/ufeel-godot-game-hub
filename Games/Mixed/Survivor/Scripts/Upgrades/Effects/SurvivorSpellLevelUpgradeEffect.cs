using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorSpellLevelUpgradeEffect : SurvivorUpgradeEffect
    {
        [Export] private string spellId = string.Empty;

        public override string? SpellId => spellId;

        public static SurvivorUpgradeDefinition CreateDefinition(SurvivorSpellDefinition spell)
        {
            string englishName = spell.DisplayName;
            string frenchName = string.IsNullOrWhiteSpace(spell.FrenchDisplayName) ? spell.DisplayName : spell.FrenchDisplayName;
            int damage = Mathf.RoundToInt(SurvivorSpellController.DamagePerLevel * 100f);
            int area = Mathf.RoundToInt(SurvivorSpellController.AreaPerLevel * 100f);
            int cooldown = Mathf.RoundToInt(SurvivorSpellController.CooldownReductionPerLevel * 100f);
            return new SurvivorUpgradeDefinition
            {
                Id = $"level_{spell.Id}",
                DisplayName = englishName,
                FrenchDisplayName = frenchName,
                Description = $"Empower {englishName}. +{damage}% damage, +{area}% area and -{cooldown}% cooldown.",
                FrenchDescription = $"Renforce {frenchName}. +{damage} % de dégâts, +{area} % de zone et -{cooldown} % de recharge.",
                Rarity = SurvivorUpgradeRarity.Uncommon,
                MaximumStacks = SurvivorSpellController.MaximumSpellLevel - 1,
                Effect = new SurvivorSpellLevelUpgradeEffect { spellId = spell.Id },
            };
        }

        public override bool CanApply(SurvivorUpgradeContext context)
        {
            return context.SpellController.CanLevelUpSpell(spellId);
        }

        public override string? ValidationError()
        {
            return string.IsNullOrWhiteSpace(spellId) ? "spell level effect needs a spell id" : null;
        }

        public override void Apply(SurvivorUpgradeContext context)
        {
            context.SpellController.LevelUpSpell(spellId);
        }
    }
}
