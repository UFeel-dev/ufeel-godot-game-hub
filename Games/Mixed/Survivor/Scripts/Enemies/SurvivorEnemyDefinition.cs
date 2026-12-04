using System;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    public enum SurvivorEnemyTier
    {
        Fodder,
        Regular,
        Heavy,
        Elite,
        Boss,
    }

    [GlobalClass]
    public partial class SurvivorEnemyDefinition : Resource
    {
        [Export] public PackedScene? Scene { get; set; }

        [Export] public string DisplayName { get; set; } = string.Empty;

        [Export] public string FrenchDisplayName { get; set; } = string.Empty;

        [Export] public SurvivorEnemyTier Tier { get; set; } = SurvivorEnemyTier.Fodder;

        [Export] public string DeathCue { get; set; } = nameof(SurvivorSound.EnemyDeath);

        [Export(PropertyHint.Range, "0.01,100,0.01,or_greater")]
        public float SpawnWeight { get; set; } = 1f;

        [Export(PropertyHint.Range, "1,20,1")]
        public int PackSize { get; set; } = 1;

        [Export(PropertyHint.Range, "0,5000,1,or_greater")]
        public float MinimumSpawnDistance { get; set; } = 680f;

        [Export(PropertyHint.Range, "0,5000,1,or_greater")]
        public float MaximumSpawnDistance { get; set; } = 900f;

        public SurvivorSound DeathSound => Enum.TryParse(DeathCue, out SurvivorSound sound) ? sound : SurvivorSound.EnemyDeath;

        public string DisplayNameFor(SpeechLanguage language)
        {
            return language == SpeechLanguage.French && !string.IsNullOrWhiteSpace(FrenchDisplayName) ? FrenchDisplayName : DisplayName;
        }

        public string? ValidationError()
        {
            if (Scene == null || string.IsNullOrWhiteSpace(DisplayName))
                return "an enemy needs a scene and a display name";

            if (!SurvivorValidation.IsPositive(SpawnWeight) || PackSize < 1 || !SurvivorValidation.IsNonNegative(MinimumSpawnDistance) ||
                !float.IsFinite(MaximumSpawnDistance) || MaximumSpawnDistance < MinimumSpawnDistance)
            {
                return $"enemy '{DisplayName}' needs a positive spawn weight and a valid spawn distance range";
            }

            return Enum.TryParse(DeathCue, out SurvivorSound _) ? null : $"enemy '{DisplayName}' names an unknown death cue";
        }
    }
}
