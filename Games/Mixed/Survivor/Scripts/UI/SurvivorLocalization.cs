using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    public static class SurvivorLocalization
    {
        public static bool IsFrench => UFeelAPI.SpeechToText.Language == SpeechLanguage.French;

        public static string Text(string english, string french)
        {
            return IsFrench ? french : english;
        }

        public static string Time(int seconds)
        {
            return $"{(seconds / 60).ToString("00", CultureInfo.InvariantCulture)}:{(seconds % 60).ToString("00", CultureInfo.InvariantCulture)}";
        }

        public static List<string> StatLines(
            int health,
            int maxHealth,
            SurvivorRunStats stats,
            int enemiesDefeated,
            int survivalSeconds,
            IEnumerable<(string Name, SurvivorSpellStats.Entry Stats)> spells)
        {
            List<string> lines = new() { $"{Text("HP", "PV")} {health}/{maxHealth}" };
            foreach (SurvivorStat stat in SurvivorRunStats.Stats)
                lines.Add($"{StatLabel(stat)} {StatValue(stat, stats.Bonus(stat))}");

            lines.Add($"{Text("KILLS", "ÉLIM.")} {enemiesDefeated}");
            lines.Add($"{Text("TIME", "TEMPS")} {Time(survivalSeconds)}");
            foreach ((string name, SurvivorSpellStats.Entry spell) in spells)
            {
                lines.Add(Text(
                    $"{name} {spell.Damage} dmg - {spell.Kills} kills - {spell.Casts} casts",
                    $"{name} {spell.Damage} dég. - {spell.Kills} élim. - {spell.Casts} lancers"));
            }

            return lines;
        }

        public static string RunSummary(int score, int seconds, bool isNewBest, string? topSpell, int topSpellDamage)
        {
            string best = isNewBest ? Text("NEW BEST!", "NOUVEAU RECORD !") : BestLine();
            string spell = topSpell == null ? string.Empty : "\n" + Text($"Top spell {topSpell} - {topSpellDamage} damage", $"Meilleur sort {topSpell} - {topSpellDamage} dégâts");
            return $"Score {score} - {Time(seconds)}{spell}\n{best}";
        }

        public static string MetaLine(SurvivorMetaUpgrade upgrade)
        {
            (string english, string french) = upgrade switch
            {
                SurvivorMetaUpgrade.Vitality => ("Vitality - +1 health", "Vitalité - +1 PV"),
                SurvivorMetaUpgrade.Might => ("Might - +5% damage", "Puissance - +5 % de dégâts"),
                SurvivorMetaUpgrade.Focus => ("Focus - -3% cooldown", "Concentration - -3 % de recharge"),
                SurvivorMetaUpgrade.Reach => ("Reach - +10% pickup range", "Portée - +10 % de ramassage"),
                SurvivorMetaUpgrade.Wisdom => ("Wisdom - +8% XP", "Sagesse - +8 % d'XP"),
                SurvivorMetaUpgrade.Greed => ("Greed - +10% essence", "Avidité - +10 % d'essence"),
                SurvivorMetaUpgrade.SecondChance => ("Second chance - revive once", "Seconde chance - une résurrection"),
                SurvivorMetaUpgrade.Reroll => ("Shuffle - redraw level-up cards", "Mélange - retirer les cartes"),
                _ => ("Arsenal - start with a spell", "Arsenal - un sort de départ"),
            };
            int rank = SurvivorMetaProgress.Rank(upgrade);
            int max = SurvivorMetaProgress.MaxRank(upgrade);
            string state = rank >= max ? "MAX" : $"{SurvivorMetaProgress.Cost(upgrade)} essence";
            return $"{Text(english, french)} - {rank}/{max} - {state}";
        }

        public static string BestLine()
        {
            if (SurvivorRecords.BestScore == 0 && SurvivorRecords.BestSeconds == 0)
                return string.Empty;

            string time = Time(SurvivorRecords.BestSeconds);
            return Text($"Best {SurvivorRecords.BestScore} - {time}", $"Record {SurvivorRecords.BestScore} - {time}");
        }

        public static string WaveLabel(int wave, bool isBreak, SurvivorWaveEvent waveEvent)
        {
            string label = $"{Text("WAVE", "VAGUE")} {wave}";
            if (isBreak)
                label += Text(" - BREAK", " - ACCALMIE");

            bool showEvent = waveEvent == SurvivorWaveEvent.DoubleExperience || (isBreak && waveEvent != SurvivorWaveEvent.None);
            return showEvent ? $"{label} - {WaveEventName(waveEvent)}" : label;
        }

        public static string WaveEventName(SurvivorWaveEvent waveEvent)
        {
            return waveEvent switch
            {
                SurvivorWaveEvent.Magnet => Text("MAGNET!", "AIMANT !"),
                SurvivorWaveEvent.Treasure => Text("TREASURE!", "TR\u00c9SOR !"),
                SurvivorWaveEvent.DoubleExperience => Text("DOUBLE XP!", "XP DOUBLE !"),
                _ => string.Empty,
            };
        }

        public static string ComboMilestone(int count)
        {
            string title = count switch
            {
                < 25 => Text("NICE!", "PAS MAL !"),
                < 50 => Text("SPICY!", "\u00c7A CHAUFFE !"),
                < 100 => Text("RAMPAGE!", "CARNAGE !"),
                < 200 => Text("UNSTOPPABLE!", "INARR\u00caTABLE !"),
                _ => Text("ARCHMAGE!", "ARCHIMAGE !"),
            };
            return $"{title} x{count}";
        }

        public static string RarityName(SurvivorUpgradeRarity rarity)
        {
            if (!IsFrench)
                return rarity.ToString().ToUpperInvariant();

            return rarity switch
            {
                SurvivorUpgradeRarity.Common => "COMMUN",
                SurvivorUpgradeRarity.Uncommon => "PEU COMMUN",
                SurvivorUpgradeRarity.Rare => "RARE",
                SurvivorUpgradeRarity.Epic => "ÉPIQUE",
                SurvivorUpgradeRarity.Legendary => "LÉGENDAIRE",
                _ => rarity.ToString().ToUpperInvariant(),
            };
        }

        public static Color RarityColor(SurvivorUpgradeRarity rarity)
        {
            return rarity switch
            {
                SurvivorUpgradeRarity.Common => new Color(0.7f, 0.75f, 0.8f),
                SurvivorUpgradeRarity.Uncommon => new Color(0.35f, 0.85f, 0.48f),
                SurvivorUpgradeRarity.Rare => new Color(0.35f, 0.68f, 1f),
                SurvivorUpgradeRarity.Epic => new Color(0.76f, 0.48f, 1f),
                SurvivorUpgradeRarity.Legendary => new Color(1f, 0.75f, 0.24f),
                _ => Colors.White,
            };
        }

        public static string StatLabel(SurvivorStat stat)
        {
            return stat switch
            {
                SurvivorStat.MoveSpeed => Text("MOVE", "VIT."),
                SurvivorStat.Damage => Text("DMG", "DÉG."),
                SurvivorStat.CooldownReduction => Text("CD", "RECH."),
                SurvivorStat.PickupRange => Text("GRAB", "RAM."),
                SurvivorStat.OrbPull => Text("ORB", "ORBES"),
                SurvivorStat.Area => Text("AREA", "ZONE"),
                SurvivorStat.ProjectileSpeed => Text("SHOTS", "TIRS"),
                SurvivorStat.Piercing => Text("PIERCE", "PÉN."),
                SurvivorStat.CriticalChance => Text("CRIT", "CRIT."),
                _ => throw new ArgumentOutOfRangeException(nameof(stat), stat, null),
            };
        }

        public static string StatValue(SurvivorStat stat, float bonus)
        {
            if (SurvivorRunStats.IsWhole(stat))
                return Mathf.RoundToInt(bonus).ToString(CultureInfo.InvariantCulture);

            string sign = stat == SurvivorStat.CooldownReduction ? "-" : "+";
            return $"{sign}{Mathf.RoundToInt(bonus * 100f).ToString(CultureInfo.InvariantCulture)}%";
        }
    }
}
