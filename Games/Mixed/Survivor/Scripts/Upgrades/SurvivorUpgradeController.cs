using System;
using System.Collections.Generic;
using System.Linq;

namespace GameHub.Survivor
{
    public sealed class SurvivorUpgradeController
    {
        private readonly Dictionary<string, SurvivorUpgradeDefinition> definitionsById =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> stacksById =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly List<SurvivorUpgradeDefinition> definitions = new();
        private readonly Random random = new();

        public SurvivorUpgradeController(SurvivorUpgradeCatalog catalog)
        {
            ArgumentNullException.ThrowIfNull(catalog);
            if (catalog.Upgrades.Count == 0)
                throw new ArgumentException("The Survivor upgrade catalog must contain at least one definition.", nameof(catalog));

            foreach (SurvivorUpgradeDefinition? definition in catalog.Upgrades)
            {
                if (definition == null ||
                    string.IsNullOrWhiteSpace(definition.Id) ||
                    string.IsNullOrWhiteSpace(definition.DisplayName) ||
                    string.IsNullOrWhiteSpace(definition.Description) ||
                    definition.Effect == null ||
                    definition.MaximumStacks <= 0 ||
                    !Enum.IsDefined(definition.Rarity) ||
                    !float.IsFinite(definition.ChoiceWeight) ||
                    definition.ChoiceWeight <= 0f)
                {
                    throw new ArgumentException("The Survivor upgrade catalog contains an incomplete or invalid definition.", nameof(catalog));
                }

                if (definition.Id.Any(character =>
                    !char.IsLetterOrDigit(character) && character != '_' && character != '-'))
                {
                    throw new ArgumentException(
                        $"Survivor upgrade id '{definition.Id}' may only contain letters, numbers, underscores, and hyphens.",
                        nameof(catalog));
                }

                string? error = definition.Effect.ValidationError();
                if (error != null)
                    throw new ArgumentException($"Survivor upgrade '{definition.Id}' has an invalid effect: {error}", nameof(catalog));

                if (!definitionsById.TryAdd(definition.Id, definition))
                    throw new ArgumentException($"Duplicate Survivor upgrade id '{definition.Id}'.", nameof(catalog));

                definitions.Add(definition);
            }

            if (!double.IsFinite(definitions.Sum(definition => definition.ChoiceWeight)))
                throw new ArgumentException("Survivor upgrade choice weights have an invalid total.", nameof(catalog));
        }

        public IReadOnlyList<SurvivorUpgradeDefinition> CreateChoices(
            SurvivorUpgradeContext context,
            int choiceCount)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(choiceCount);

            List<SurvivorUpgradeDefinition> eligible = definitions
                .Where(definition =>
                    GetStackCount(definition.Id) < definition.MaximumStacks &&
                    definition.Effect!.CanApply(context))
                .ToList();
            List<SurvivorUpgradeDefinition> choices = new(Math.Min(choiceCount, eligible.Count));

            while (choices.Count < choiceCount && eligible.Count > 0)
            {
                double totalWeight = eligible.Sum(definition =>
                    definition.ChoiceWeight * RarityWeight(definition.Rarity));
                double draw = random.NextDouble() * totalWeight;
                int selectedIndex = eligible.Count - 1;
                for (int i = 0; i < eligible.Count; i++)
                {
                    draw -= eligible[i].ChoiceWeight * RarityWeight(eligible[i].Rarity);
                    if (draw < 0d)
                    {
                        selectedIndex = i;
                        break;
                    }
                }

                choices.Add(eligible[selectedIndex]);
                eligible.RemoveAt(selectedIndex);
            }

            return choices;
        }

        public void Apply(SurvivorUpgradeDefinition definition, SurvivorUpgradeContext context)
        {
            ArgumentNullException.ThrowIfNull(definition);
            ArgumentNullException.ThrowIfNull(context);
            if (!definitionsById.TryGetValue(definition.Id, out SurvivorUpgradeDefinition? registered) ||
                !ReferenceEquals(registered, definition))
            {
                throw new ArgumentException("The selected upgrade is not part of this run's catalog.", nameof(definition));
            }

            int currentStacks = GetStackCount(definition.Id);
            if (currentStacks >= definition.MaximumStacks || !definition.Effect!.CanApply(context))
                throw new InvalidOperationException($"Survivor upgrade '{definition.Id}' can no longer be applied.");

            definition.Effect.Apply(context);
            stacksById[definition.Id] = checked(currentStacks + 1);
        }

        public int GetStackCount(string id)
        {
            return stacksById.TryGetValue(id, out int stacks) ? stacks : 0;
        }

        public void Reset()
        {
            stacksById.Clear();
        }

        private static double RarityWeight(SurvivorUpgradeRarity rarity)
        {
            return rarity switch
            {
                SurvivorUpgradeRarity.Common => 1d,
                SurvivorUpgradeRarity.Uncommon => 0.5d,
                SurvivorUpgradeRarity.Rare => 0.22d,
                SurvivorUpgradeRarity.Epic => 0.09d,
                SurvivorUpgradeRarity.Legendary => 0.035d,
                _ => throw new ArgumentOutOfRangeException(nameof(rarity), rarity, null),
            };
        }
    }
}
