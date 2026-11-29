using System.IO;
using Godot;

namespace UFeel
{
    public static class UFeelPackagePaths
    {
        public const string NativeFolder = "res://addons/ufeel/native/linux-x86_64";

        public const string ExportFolder = "ufeel";

        public const string LibraryFile = "libufeel_wrapper.so";

        public static string NativeRoot => OS.HasFeature("template")
            ? Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath()) ?? string.Empty, ExportFolder)
            : ProjectSettings.GlobalizePath(NativeFolder);
    }
}
