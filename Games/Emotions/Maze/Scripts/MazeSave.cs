using GameHub.Common;
using Godot;

namespace GameHub.Maze
{
    public static class MazeSave
    {
        private const string UnlockedKey = "GameHub.Maze.UnlockedLevels";
        private const string BestKey = "GameHub.Maze.UnlimitedBest";

        public static int UnlockedLevels => Mathf.Max(1, UserPrefs.GetInt(UnlockedKey, 1));

        public static int UnlimitedBest => UserPrefs.GetInt(BestKey, 0);

        public static bool IsUnlocked(int levelIndex) => levelIndex < UnlockedLevels;

        public static bool IsCleared(int levelIndex) => levelIndex + 1 < UnlockedLevels;

        public static bool IsUnlimitedUnlocked(int levelCount) => UnlockedLevels > levelCount;

        public static void CompleteLevel(int levelIndex)
        {
            if (levelIndex + 2 <= UnlockedLevels)
                return;

            UserPrefs.SetInt(UnlockedKey, levelIndex + 2);
            UserPrefs.Save();
        }

        public static void RecordUnlimited(int cleared)
        {
            if (cleared <= UnlimitedBest)
                return;

            UserPrefs.SetInt(BestKey, cleared);
            UserPrefs.Save();
        }

        public static void Reset()
        {
            UserPrefs.DeleteKey(UnlockedKey);
            UserPrefs.DeleteKey(BestKey);
            UserPrefs.Save();
        }
    }
}
