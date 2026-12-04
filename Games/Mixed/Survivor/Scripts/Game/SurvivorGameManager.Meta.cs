using System;
using System.Linq;
using GameHub.Common;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    public partial class SurvivorGameManager
    {
        private const float MightPerRank = 0.05f;
        private const float FocusPerRank = 0.03f;
        private const float ReachPerRank = 0.1f;
        private const float WisdomPerRank = 0.08f;
        private const float GreedPerRank = 0.1f;
        private const int SecondChanceHealth = 2;
        private const float SecondChanceInvulnerability = 2f;
        private const int KillsPerEssence = 10;
        private const int SecondsPerEssence = 10;
        private const int EliteEssence = 5;
        private const int BossEssence = 25;
        private const int ClearEssence = 20;

        private static readonly Color SecondChanceColor = new(1f, 0.85f, 0.4f);

        private float experienceMultiplier = 1f;
        private int secondChances;
        private int shuffles;
        private int elitesDefeated;
        private int bossesDefeated;

        private void ResetMetaRun()
        {
            experienceMultiplier = 1f;
            secondChances = 0;
            shuffles = 0;
            elitesDefeated = 0;
            bossesDefeated = 0;
        }

        private void ApplyMeta()
        {
            int vitality = SurvivorMetaProgress.Rank(SurvivorMetaUpgrade.Vitality);
            if (vitality > 0)
                playerHealth.IncreaseMaxHealth(vitality);

            Stats.Add(SurvivorStat.Damage, MightPerRank * SurvivorMetaProgress.Rank(SurvivorMetaUpgrade.Might));
            Stats.Add(SurvivorStat.CooldownReduction, FocusPerRank * SurvivorMetaProgress.Rank(SurvivorMetaUpgrade.Focus));
            Stats.Add(SurvivorStat.PickupRange, ReachPerRank * SurvivorMetaProgress.Rank(SurvivorMetaUpgrade.Reach));
            experienceMultiplier = 1f + (WisdomPerRank * SurvivorMetaProgress.Rank(SurvivorMetaUpgrade.Wisdom));
            secondChances = SurvivorMetaProgress.Rank(SurvivorMetaUpgrade.SecondChance);
            shuffles = SurvivorMetaProgress.Rank(SurvivorMetaUpgrade.Reroll);

            string[] locked = spellController.BaseSpellDefinitions
                .Where(spell => spellController.CanUnlockSpell(spell.Id))
                .Select(spell => spell.Id)
                .OrderBy(_ => GD.Randi())
                .Take(SurvivorMetaProgress.Rank(SurvivorMetaUpgrade.Arsenal))
                .ToArray();
            foreach (string spellId in locked)
                spellController.UnlockSpell(spellId);
        }

        private bool TryUseSecondChance()
        {
            if (secondChances <= 0)
                return false;

            secondChances--;
            playerHealth.Revive(SecondChanceHealth);
            player!.Buffs.GrantInvulnerability(SecondChanceInvulnerability);
            PushEnemiesAway(SecondChanceColor);
            SurvivorSounds.Play(SurvivorSound.LevelUp);
            hud!.ShowBanner(SurvivorLocalization.Text("SECOND CHANCE", "SECONDE CHANCE"), SecondChanceColor);
            return true;
        }

        private int AwardEssence(bool victory, int seconds)
        {
            int earned = (score.EnemiesDefeated / KillsPerEssence) + (seconds / SecondsPerEssence) +
                (elitesDefeated * EliteEssence) + (bossesDefeated * BossEssence) + (victory ? ClearEssence : 0);
            earned = Mathf.RoundToInt(earned * (1f + (GreedPerRank * SurvivorMetaProgress.Rank(SurvivorMetaUpgrade.Greed))));
            SurvivorMetaProgress.AddEssence(earned);
            if (victory && !stage.Endless)
                SurvivorMetaProgress.MarkCleared(stage.Id);

            return earned;
        }

        private string? ShufflePrompt()
        {
            if (shuffles <= 0)
                return null;

            string word = SurvivorSpellController.ShuffleCommand(UFeelAPI.SpeechToText.Language).ToUpperInvariant();
            return SurvivorLocalization.Text($"\"{word}\" OR R TO SHUFFLE ({shuffles})", $"\"{word}\" OU R POUR MÉLANGER ({shuffles})");
        }

        private bool TryShuffle()
        {
            if (shuffles <= 0 || state != SurvivorGameState.UpgradeSelection || currentUpgradeChoices.Count == 0)
                return false;

            shuffles--;
            pendingUpgrades++;
            currentUpgradeChoices = Array.Empty<SurvivorUpgradeDefinition>();
            GameSounds.Play(SoundCue.MenuMove);
            OpenNextUpgrade();
            return true;
        }
    }
}
