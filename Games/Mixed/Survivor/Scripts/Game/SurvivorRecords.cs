using System;
using GameHub.Common;

namespace GameHub.Survivor
{
    public static class SurvivorRecords
    {
        private const string BestScoreKey = "GameHub.Survivor.BestScore";
        private const string BestTimeKey = "GameHub.Survivor.BestTime";

        public static int BestScore => UserPrefs.GetInt(BestScoreKey, 0);

        public static int BestSeconds => UserPrefs.GetInt(BestTimeKey, 0);

        public static void Reset()
        {
            UserPrefs.SetInt(BestScoreKey, 0);
            UserPrefs.SetInt(BestTimeKey, 0);
            UserPrefs.Save();
        }

        public static bool Submit(int score, int seconds)
        {
            bool isBest = score > BestScore || seconds > BestSeconds;
            if (!isBest)
                return false;

            UserPrefs.SetInt(BestScoreKey, Math.Max(score, BestScore));
            UserPrefs.SetInt(BestTimeKey, Math.Max(seconds, BestSeconds));
            UserPrefs.Save();
            return true;
        }
    }
}
