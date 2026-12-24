using Godot;

namespace GameHub.Common
{
    public static class UserPrefs
    {
        private const string Path = "user://settings.cfg";
        private const string TemporaryPath = Path + ".tmp";
        private const string DamagedPath = Path + ".damaged";
        private const string Section = "prefs";

        private static ConfigFile? file;
        private static bool dirty;

        public static bool HasKey(string key) => File.HasSectionKey(Section, key);

        public static int GetInt(string key, int fallback = 0) => (int)File.GetValue(Section, key, fallback);

        public static long GetLong(string key, long fallback = 0) => (long)File.GetValue(Section, key, fallback);

        public static float GetFloat(string key, float fallback = 0f) => (float)File.GetValue(Section, key, fallback);

        public static string GetString(string key, string fallback = "") => (string)File.GetValue(Section, key, fallback);

        public static void SetInt(string key, int value) => Set(key, value);

        public static void SetLong(string key, long value) => Set(key, value);

        public static void SetFloat(string key, float value) => Set(key, value);

        public static void SetString(string key, string value) => Set(key, value);

        public static void DeleteKey(string key)
        {
            if (!HasKey(key))
                return;

            File.EraseSectionKey(Section, key);
            dirty = true;
        }

        public static void Save()
        {
            if (!dirty)
                return;

            Error error = File.Save(TemporaryPath);
            if (error == Error.Ok)
                error = DirAccess.RenameAbsolute(TemporaryPath, Path);
            if (error != Error.Ok)
            {
                GD.PushWarning($"The settings could not be saved ({error}).");
                return;
            }

            dirty = false;
        }

        private static ConfigFile File
        {
            get
            {
                if (file != null)
                    return file;

                file = new ConfigFile();
                Error error = file.Load(Path);
                if (error is not (Error.Ok or Error.FileNotFound))
                {
                    GD.PushWarning($"Some settings could not be read ({error}). The file is kept as {DamagedPath}.");
                    DirAccess.CopyAbsolute(Path, DamagedPath);
                }

                return file;
            }
        }

        private static void Set(string key, Variant value)
        {
            File.SetValue(Section, key, value);
            dirty = true;
        }
    }
}
