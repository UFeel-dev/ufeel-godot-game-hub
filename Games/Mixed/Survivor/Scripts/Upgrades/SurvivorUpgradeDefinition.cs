using Godot;
using UFeel;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorUpgradeDefinition : Resource
    {
        [Export] public string Id { get; set; } = string.Empty;

        [Export] public string DisplayName { get; set; } = string.Empty;

        [Export] public string FrenchDisplayName { get; set; } = string.Empty;

        [Export(PropertyHint.MultilineText)] public string Description { get; set; } = string.Empty;

        [Export(PropertyHint.MultilineText)] public string FrenchDescription { get; set; } = string.Empty;

        [Export] public SurvivorUpgradeRarity Rarity { get; set; } = SurvivorUpgradeRarity.Common;

        [Export] public SurvivorUpgradeEffect? Effect { get; set; }

        [Export(PropertyHint.Range, "1,100,1,or_greater")]
        public int MaximumStacks { get; set; } = 1;

        [Export(PropertyHint.Range, "0.01,100,0.01,or_greater")]
        public float ChoiceWeight { get; set; } = 1f;

        [Export] public bool IsFallback { get; set; }

        public string DisplayNameFor(SpeechLanguage language)
        {
            return language == SpeechLanguage.French && !string.IsNullOrWhiteSpace(FrenchDisplayName)
                ? FrenchDisplayName
                : DisplayName;
        }

        public string DescriptionFor(SpeechLanguage language)
        {
            return language == SpeechLanguage.French && !string.IsNullOrWhiteSpace(FrenchDescription)
                ? FrenchDescription
                : Description;
        }
    }
}
