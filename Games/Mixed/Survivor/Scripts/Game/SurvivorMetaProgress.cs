using System;
using System.Collections.Generic;
using Godot;

namespace GameHub.Survivor
{
    public enum SurvivorMetaUpgrade
    {
        Vitality,
        Might,
        Focus,
        Reach,
        Wisdom,
        Greed,
        SecondChance,
        Reroll,
        Arsenal,
    }

    public static class SurvivorMetaProgress
    {
        private const string Path = "user://survivor_meta.cfg";
        private const int Version = 1;
        private const string Section = "meta";
        private const string RanksSection = "ranks";

        private static readonly HashSet<string> Cleared = new();
        private static readonly Dictionary<SurvivorMetaUpgrade, int> Ranks = new();
        private static bool loaded;
        private static int essence;
        private static string lastStage = string.Empty;

        public static int Essence
        {
            get
            {
                Load();
                return essence;
            }
        }

        public static IReadOnlyList<SurvivorMetaUpgrade> Upgrades { get; } = Enum.GetValues<SurvivorMetaUpgrade>();

        public static string LastStage
        {
            get
            {
                Load();
                return lastStage;
            }

            set
            {
                Load();
                if (lastStage == value)
                    return;

                lastStage = value;
                Save();
            }
        }

        public static int MaxRank(SurvivorMetaUpgrade upgrade)
        {
            return upgrade switch
            {
                SurvivorMetaUpgrade.Might => 4,
                SurvivorMetaUpgrade.SecondChance => 1,
                SurvivorMetaUpgrade.Arsenal => 2,
                _ => 3,
            };
        }

        public static float Amount(SurvivorMetaUpgrade upgrade)
        {
            return upgrade switch
            {
                SurvivorMetaUpgrade.Might => 0.05f,
                SurvivorMetaUpgrade.Focus => 0.03f,
                SurvivorMetaUpgrade.Reach => 0.1f,
                SurvivorMetaUpgrade.Wisdom => 0.08f,
                SurvivorMetaUpgrade.Greed => 0.1f,
                _ => 1f,
            };
        }

        public static int Cost(SurvivorMetaUpgrade upgrade)
        {
            int baseCost = upgrade switch
            {
                SurvivorMetaUpgrade.Vitality => 30,
                SurvivorMetaUpgrade.Might => 25,
                SurvivorMetaUpgrade.Focus => 30,
                SurvivorMetaUpgrade.Reach => 15,
                SurvivorMetaUpgrade.Wisdom => 25,
                SurvivorMetaUpgrade.Greed => 20,
                SurvivorMetaUpgrade.SecondChance => 120,
                SurvivorMetaUpgrade.Reroll => 40,
                _ => 60,
            };
            return baseCost * (Rank(upgrade) + 1);
        }

        public static int Rank(SurvivorMetaUpgrade upgrade)
        {
            Load();
            return Ranks.TryGetValue(upgrade, out int rank) ? rank : 0;
        }

        public static bool CanBuy(SurvivorMetaUpgrade upgrade) => Rank(upgrade) < MaxRank(upgrade) && Essence >= Cost(upgrade);

        public static bool Buy(SurvivorMetaUpgrade upgrade)
        {
            if (!CanBuy(upgrade))
                return false;

            essence -= Cost(upgrade);
            Ranks[upgrade] = Rank(upgrade) + 1;
            Save();
            return true;
        }

        public static void AddEssence(int amount)
        {
            Load();
            essence = Math.Max(0, essence + amount);
            Save();
        }

        public static bool IsCleared(string stageId)
        {
            Load();
            return Cleared.Contains(stageId);
        }

        public static void MarkCleared(string stageId)
        {
            Load();
            if (Cleared.Add(stageId))
                Save();
        }

        public static bool IsUnlocked(SurvivorStageDefinition stage)
        {
            return string.IsNullOrEmpty(stage.RequiredStage) || IsCleared(stage.RequiredStage);
        }

        public static void Reset()
        {
            loaded = true;
            essence = 0;
            lastStage = string.Empty;
            Ranks.Clear();
            Cleared.Clear();
            Save();
        }

        private static void Load()
        {
            if (loaded)
                return;

            loaded = true;
            ConfigFile file = new();
            if (file.Load(Path) != Error.Ok || (int)file.GetValue(Section, "version", 0) != Version)
                return;

            essence = (int)file.GetValue(Section, "essence", 0);
            lastStage = (string)file.GetValue(Section, "stage", string.Empty);
            foreach (string stage in (string[])file.GetValue(Section, "cleared", Array.Empty<string>()))
                Cleared.Add(stage);

            foreach (SurvivorMetaUpgrade upgrade in Upgrades)
                Ranks[upgrade] = Math.Clamp((int)file.GetValue(RanksSection, upgrade.ToString(), 0), 0, MaxRank(upgrade));
        }

        private static void Save()
        {
            ConfigFile file = new();
            file.SetValue(Section, "version", Version);
            file.SetValue(Section, "essence", essence);
            file.SetValue(Section, "stage", lastStage);
            string[] cleared = new string[Cleared.Count];
            Cleared.CopyTo(cleared);
            file.SetValue(Section, "cleared", cleared);
            foreach ((SurvivorMetaUpgrade upgrade, int rank) in Ranks)
                file.SetValue(RanksSection, upgrade.ToString(), rank);

            if (file.Save(Path) != Error.Ok)
                GD.PushError($"Survivor could not save its progress to {Path}.");
        }
    }
}
