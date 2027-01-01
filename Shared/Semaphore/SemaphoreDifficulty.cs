using System;
using System.Collections.Generic;
using GameHub.Platform;

namespace GameHub.Semaphore
{
    public sealed class SemaphoreDifficulty
    {
        private const string SelectedKey = "GameHub.Semaphore.Difficulty";
        private const string EasyBestKey = "GameHub.Semaphore.Best";

        private readonly string bestKey;

        private SemaphoreDifficulty(string name, string bestKey)
        {
            Name = name;
            this.bestKey = bestKey;
        }

        public static SemaphoreDifficulty Easy { get; } = new("Easy", EasyBestKey)
        {
            Patience = 5f,
            FirstLetterSeconds = 6.5f,
            LastLetterSeconds = 2.8f,
            HardestAfter = 18,
            GuidedShips = 2,
            FirstHintDelay = 0.3f,
            HintDelayStep = 0.3f,
            LongestHintDelay = 2.4f,
        };

        public static SemaphoreDifficulty Medium { get; } = new("Medium", EasyBestKey + ".Medium")
        {
            Patience = 5f,
            FirstLetterSeconds = 4.5f,
            LastLetterSeconds = 2.2f,
            HardestAfter = 15,
            SkippedShips = 3,
            FirstHintDelay = 2f,
            HintDelayStep = 0.2f,
            LongestHintDelay = 4f,
        };

        public static SemaphoreDifficulty Hard { get; } = new("Hard", EasyBestKey + ".Hard")
        {
            Patience = 4f,
            FirstLetterSeconds = 3.5f,
            LastLetterSeconds = 1.8f,
            HardestAfter = 12,
            SkippedShips = 12,
            FirstHintDelay = float.PositiveInfinity,
            LongestHintDelay = float.PositiveInfinity,
        };

        public static IReadOnlyList<SemaphoreDifficulty> All { get; } = new[] { Easy, Medium, Hard };

        public static int Selected => Math.Clamp(HubServices.Preferences.GetInt(SelectedKey, 0), 0, All.Count - 1);

        public string Name { get; }

        public float Patience { get; private init; }

        public float FirstLetterSeconds { get; private init; }

        public float LastLetterSeconds { get; private init; }

        public int HardestAfter { get; private init; }

        public int SkippedShips { get; private init; }

        public int GuidedShips { get; private init; }

        public float FirstHintDelay { get; private init; }

        public float HintDelayStep { get; private init; }

        public float LongestHintDelay { get; private init; }

        public int Best => HubServices.Preferences.GetInt(bestKey, 0);

        public static void Select(int index)
        {
            HubServices.Preferences.SetInt(SelectedKey, index);
            HubServices.Preferences.Save();
        }

        public void SaveBest(int best)
        {
            HubServices.Preferences.SetInt(bestKey, best);
            HubServices.Preferences.Save();
        }

        public float LetterSeconds(int docked)
        {
            return FirstLetterSeconds + ((LastLetterSeconds - FirstLetterSeconds) * MathF.Min(1f, docked / (float)HardestAfter));
        }

        public float HintDelay(int docked)
        {
            return docked < GuidedShips ? 0f : MathF.Min(LongestHintDelay, FirstHintDelay + ((docked - GuidedShips) * HintDelayStep));
        }
    }
}
