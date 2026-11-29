#if TOOLS
using Godot;

namespace UFeel
{
    [Tool]
    public partial class UFeelPlugin : EditorPlugin
    {
        private const string AutoloadName = "UFeelAPI";
        private const string AutoloadPath = "res://addons/ufeel/Runtime/UFeelAPI.cs";

        private UFeelExportPlugin? exporter;

        public override void _EnablePlugin()
        {
            AddAutoloadSingleton(AutoloadName, AutoloadPath);
        }

        public override void _DisablePlugin()
        {
            RemoveAutoloadSingleton(AutoloadName);
        }

        public override void _EnterTree()
        {
            exporter = new UFeelExportPlugin();
            AddExportPlugin(exporter);
        }

        public override void _ExitTree()
        {
            if (exporter == null)
                return;

            RemoveExportPlugin(exporter);
            exporter = null;
        }
    }
}
#endif
