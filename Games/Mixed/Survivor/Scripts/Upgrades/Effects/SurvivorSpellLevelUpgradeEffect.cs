using System.Collections.Generic;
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
            (float damage, float area, float effect) = SurvivorSpellLevels.PerLevel(spell.Role);
            List<string> english = new();
            List<string> french = new();
            if (spell.Effect?.DealsDamage != false)
                AddPart(english, french, damage, "damage", "de dégâts");
            AddPart(english, french, area, "area", "de zone");
            (string englishEffect, string frenchEffect) = spell.Role switch
            {
                SurvivorSpellRole.Control => ("status duration", "de durée des effets"),
                SurvivorSpellRole.Mobility => ("distance", "de distance"),
                _ => ("strength and duration", "de puissance et de durée"),
            };
            AddPart(english, french, effect, englishEffect, frenchEffect);
            int cooldown = Mathf.RoundToInt((1f - SurvivorSpellLevels.CooldownPerLevel) * 100f);
            english.Add($"-{cooldown}% cooldown");
            french.Add($"-{cooldown} % de recharge");
            return new SurvivorUpgradeDefinition
            {
                Id = $"level_{spell.Id}",
                DisplayName = englishName,
                FrenchDisplayName = frenchName,
                Description = $"Empower {englishName}. {Join(english, "and")}.",
                FrenchDescription = $"Renforce {frenchName}. {Join(french, "et")}.",
                Rarity = SurvivorUpgradeRarity.Uncommon,
                MaximumStacks = SurvivorSpellController.MaximumSpellLevel - 1,
                Effect = new SurvivorSpellLevelUpgradeEffect { spellId = spell.Id },
            };
        }

        private static void AddPart(List<string> english, List<string> french, float perLevel, string englishLabel, string frenchLabel)
        {
            if (perLevel <= 0f)
                return;

            int percent = Mathf.RoundToInt(perLevel * 100f);
            english.Add($"+{percent}% {englishLabel}");
            french.Add($"+{percent} % {frenchLabel}");
        }

        private static string Join(List<string> parts, string conjunction)
        {
            return parts.Count == 1 ? parts[0] : $"{string.Join(", ", parts.GetRange(0, parts.Count - 1))} {conjunction} {parts[^1]}";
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
