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

        public static string[] StatLines(SurvivorStatSnapshot snapshot)
        {
            return new[]
            {
                $"{Text("HP", "PV")} {snapshot.Health}/{snapshot.MaxHealth}",
                $"{Text("MOVE", "VIT.")} {snapshot.MovementSpeed:0}",
                $"{Text("DMG", "DEG.")} +{snapshot.SpellDamageBonus}",
                $"{Text("CD", "RECH.")} -{snapshot.CooldownReductionPercent}%",
                $"{Text("GRAB", "RAM.")} +{snapshot.GrabRangeBonusPercent}%",
                $"{Text("ORB", "ORBES")} +{snapshot.OrbSpeedBonusPercent}%",
                $"{Text("AREA", "ZONE")} +{snapshot.SpellAreaBonusPercent}%",
                $"{Text("SHOTS", "TIRS")} +{snapshot.ProjectileSpeedBonusPercent}%",
                $"{Text("PIERCE", "PEN.")} {snapshot.ProjectilePiercing}",
                $"{Text("KILLS", "ELIM.")} {snapshot.EnemiesDefeated}",
                $"{Text("TIME", "TEMPS")} {snapshot.SurvivalSeconds / 60:00}:{snapshot.SurvivalSeconds % 60:00}",
            };
        }

        public static string MenuText(string english)
        {
            if (!IsFrench)
                return english;

            return english switch
            {
                "Start" => "D\u00e9marrer",
                "Hub" => "Accueil",
                "Pause" => "Pause",
                "Resume" => "Reprendre",
                "Stats" => "Stats",
                "Voice unavailable" => "Voix indisponible",
                "Defeat" => "D\u00e9faite",
                "Retry" => "Recommencer",
                "Select" => "S\u00e9lectionner",
                "Choose" => "Choisir",
                "Back" => "Retour",
                _ => english,
            };
        }

        public static string EmotionName(EmotionType emotion)
        {
            if (!IsFrench)
                return emotion.ToString().ToUpperInvariant();

            return emotion switch
            {
                EmotionType.Angry => "EN COL\u00c8RE",
                EmotionType.Disgusted => "D\u00c9GO\u00dbT",
                EmotionType.Fearful => "EFFRAY\u00c9",
                EmotionType.Happy => "HEUREUX",
                EmotionType.Neutral => "NEUTRE",
                EmotionType.Sad => "TRISTE",
                EmotionType.Surprised => "SURPRIS",
                _ => "AUCUNE",
            };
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
                SurvivorUpgradeRarity.Epic => "\u00c9PIQUE",
                SurvivorUpgradeRarity.Legendary => "L\u00c9GENDAIRE",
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
    }
}
