using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public static class RhythmSettings
    {
        private const int DefaultScrollTimeMs = 900;
        private const int MinScrollTimeMs = 400;
        private const int MaxScrollTimeMs = 2000;
        private const int ScrollStepMs = 50;
        private const int MaxAudioOffsetMs = 300;
        private const int OffsetStepMs = 5;
        private const int DefaultFlashPercent = 100;
        private const int FlashStepPercent = 10;

        private const string ScrollKey = "GameHub.RhythmGame.ScrollTimeMs";
        private const string OffsetKey = "GameHub.RhythmGame.AudioOffsetMs";
        private const string FlashKey = "GameHub.RhythmGame.FlashPercent";
        private const string StyleKey = "GameHub.RhythmGame.NoteStyle";
        private const string ShowKeysKey = "GameHub.RhythmGame.ShowKeys";

        private static readonly string[] StoredKeys = { ScrollKey, OffsetKey, FlashKey, StyleKey, ShowKeysKey };

        public static int ScrollTimeMs => Mathf.Clamp(UserPrefs.GetInt(ScrollKey, DefaultScrollTimeMs), MinScrollTimeMs, MaxScrollTimeMs);

        public static int AudioOffsetMs => Mathf.Clamp(UserPrefs.GetInt(OffsetKey, 0), -MaxAudioOffsetMs, MaxAudioOffsetMs);

        public static int FlashPercent => Mathf.Clamp(UserPrefs.GetInt(FlashKey, DefaultFlashPercent), 0, 100);

        public static NoteStyle NoteStyle => UserPrefs.GetInt(StyleKey, (int)NoteStyle.Arrows) == (int)NoteStyle.Circles ? NoteStyle.Circles : NoteStyle.Arrows;

        public static bool ShowKeys => UserPrefs.GetInt(ShowKeysKey, 1) != 0;

        public static int AdjustScroll(int steps, bool fine)
        {
            int value = Mathf.Clamp(ScrollTimeMs + (steps * (fine ? 1 : ScrollStepMs)), MinScrollTimeMs, MaxScrollTimeMs);
            UserPrefs.SetInt(ScrollKey, value);
            return value;
        }

        public static int AdjustOffset(int steps, bool fine)
        {
            int value = Mathf.Clamp(AudioOffsetMs + (steps * (fine ? 1 : OffsetStepMs)), -MaxAudioOffsetMs, MaxAudioOffsetMs);
            UserPrefs.SetInt(OffsetKey, value);
            return value;
        }

        public static void SetAudioOffset(int milliseconds)
        {
            UserPrefs.SetInt(OffsetKey, Mathf.Clamp(milliseconds, -MaxAudioOffsetMs, MaxAudioOffsetMs));
            UserPrefs.Save();
        }

        public static int AdjustFlash(int steps, bool fine)
        {
            int value = Mathf.Clamp(FlashPercent + (steps * (fine ? 1 : FlashStepPercent)), 0, 100);
            UserPrefs.SetInt(FlashKey, value);
            return value;
        }

        public static void ToggleNoteStyle()
        {
            UserPrefs.SetInt(StyleKey, (int)(NoteStyle == NoteStyle.Arrows ? NoteStyle.Circles : NoteStyle.Arrows));
        }

        public static void ToggleShowKeys()
        {
            UserPrefs.SetInt(ShowKeysKey, ShowKeys ? 0 : 1);
        }

        public static void ResetDefaults()
        {
            foreach (string key in StoredKeys)
                UserPrefs.DeleteKey(key);
        }
    }
}
