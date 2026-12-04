using System.Collections.Generic;

namespace GameHub.Survivor
{
    public sealed record SurvivorUpgradeCard(SurvivorUpgradeDefinition Definition, IReadOnlyList<string> Phrases, int SpellLevel);
}
