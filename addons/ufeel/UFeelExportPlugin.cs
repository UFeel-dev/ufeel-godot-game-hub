#if TOOLS
using System;
using System.IO;
using System.Linq;
using Godot;

namespace UFeel
{
    [Tool]
    public partial class UFeelExportPlugin : EditorExportPlugin
    {
        private string? exportDirectory;

        public override string _GetName()
        {
            return "UFeel";
        }

        public override void _ExportBegin(string[] features, bool isDebug, string path, uint flags)
        {
            if (!features.Contains("linux"))
            {
                exportDirectory = null;
                return;
            }

            string output = Path.IsPathRooted(path) ? path : Path.Combine(ProjectSettings.GlobalizePath("res://"), path);
            exportDirectory = Path.GetDirectoryName(Path.GetFullPath(output));
        }

        public override void _ExportEnd()
        {
            if (exportDirectory == null)
                return;

            string source = ProjectSettings.GlobalizePath(UFeelPackagePaths.NativeFolder);
            string destination = Path.Combine(exportDirectory, UFeelPackagePaths.ExportFolder);
            foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                string target = Path.Combine(destination, Path.GetRelativePath(source, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target) ?? destination);
                File.Copy(file, target, true);
            }

            exportDirectory = null;
        }
    }
}
#endif
