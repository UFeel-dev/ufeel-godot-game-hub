using System;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorSpellDefinition : Resource
    {
        [Export] public string Id { get; set; } = string.Empty;

        [Export] public string DisplayName { get; set; } = string.Empty;

        [Export] public string FrenchDisplayName { get; set; } = string.Empty;

        [Export] public bool StartsUnlocked { get; set; } = true;

        [Export] public Godot.Collections.Array<string> EnglishCommandPhrases { get; private set; } = new();

        [Export] public Godot.Collections.Array<string> FrenchCommandPhrases { get; private set; } = new();

        [Export] public Godot.Collections.Array<string> GermanCommandPhrases { get; private set; } = new();

        [Export] public SurvivorSpellEffect? Effect { get; set; }

        [Export(PropertyHint.Range, "0.1,60,0.1,or_greater")]
        public float CooldownSeconds { get; set; } = 4f;

        [Export] public Color IconColor { get; set; } = new(1f, 0.44f, 0.12f, 1f);

        [Export] public SurvivorSpellRole Role { get; set; } = SurvivorSpellRole.Damage;

        [Export] public string CastCue { get; set; } = nameof(SurvivorSound.CastArcane);

        [Export] public string ImpactCue { get; set; } = string.Empty;

        public Godot.Collections.Array<string> PhrasesFor(SpeechLanguage language)
        {
            return language switch
            {
                SpeechLanguage.English => EnglishCommandPhrases,
                SpeechLanguage.French => FrenchCommandPhrases,
                SpeechLanguage.German => GermanCommandPhrases,
                _ => throw new ArgumentOutOfRangeException(nameof(language), language, null),
            };
        }

        public string DisplayNameFor(SpeechLanguage language)
        {
            return language == SpeechLanguage.French && !string.IsNullOrWhiteSpace(FrenchDisplayName)
                ? FrenchDisplayName
                : DisplayName;
        }
    }
}
