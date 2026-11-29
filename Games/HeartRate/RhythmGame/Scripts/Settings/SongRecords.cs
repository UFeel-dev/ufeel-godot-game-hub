using System;
using GameHub.Common;

namespace GameHub.RhythmGame
{
    public static class SongRecords
    {
        private const string Prefix = "GameHub.RhythmGame.Best.";

        public static SongRecord Load(RhythmSong song)
        {
            string key = Prefix + song.Id;
            if (!UserPrefs.HasKey(key + ".Score"))
                return default;

            return new SongRecord(
                UserPrefs.GetInt(key + ".Score"),
                UserPrefs.GetFloat(key + ".Accuracy"),
                (Grade)UserPrefs.GetInt(key + ".Grade", (int)Grade.D),
                UserPrefs.GetFloat(key + ".Base", DifficultySettings.BaseDefault),
                UserPrefs.GetFloat(key + ".Scaling", DifficultySettings.ScalingDefault));
        }

        public static bool TrySaveBest(RunResult result)
        {
            if (result.Failed)
                return false;

            int score = (int)Math.Min(result.Score, int.MaxValue);
            SongRecord current = Load(result.Song);
            if (current.HasRecord && current.Score >= score)
                return false;

            string key = Prefix + result.Song.Id;
            UserPrefs.SetInt(key + ".Score", score);
            UserPrefs.SetFloat(key + ".Accuracy", (float)result.Accuracy);
            UserPrefs.SetInt(key + ".Grade", (int)result.Grade);
            UserPrefs.SetFloat(key + ".Base", result.BaseLevel);
            UserPrefs.SetFloat(key + ".Scaling", result.Scaling);
            UserPrefs.Save();
            return true;
        }
    }
}
