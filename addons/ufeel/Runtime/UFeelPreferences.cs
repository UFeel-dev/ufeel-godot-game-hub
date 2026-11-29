using Godot;

namespace UFeel
{
    internal static class UFeelPreferences
    {
        private const string Path = "user://ufeel.cfg";
        private const string Section = "UFeel";

        public static string GetString(string key)
        {
            ConfigFile file = Load();
            return (string)file.GetValue(Section, key, string.Empty);
        }

        public static void SetString(string key, string value)
        {
            ConfigFile file = Load();
            file.SetValue(Section, key, value);
            file.Save(Path);
        }

        public static void Remove(string key)
        {
            ConfigFile file = Load();
            if (!file.HasSectionKey(Section, key))
                return;

            file.EraseSectionKey(Section, key);
            file.Save(Path);
        }

        private static ConfigFile Load()
        {
            ConfigFile file = new();
            file.Load(Path);
            return file;
        }
    }
}
