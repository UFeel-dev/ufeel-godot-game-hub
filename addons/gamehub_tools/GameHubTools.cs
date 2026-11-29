#if TOOLS
using GameHub.Common.Editor;
using Godot;

namespace GameHub.Tools
{
    [Tool]
    public partial class GameHubTools : EditorPlugin
    {
        private static readonly (string Name, System.Action Run)[] Items =
        {
            ("Bake Common Sounds", GameSoundBaker.Bake),
        };

        public override void _EnterTree()
        {
            foreach ((string name, System.Action run) in Items)
                AddToolMenuItem(name, Callable.From(run));
        }

        public override void _ExitTree()
        {
            foreach ((string name, _) in Items)
                RemoveToolMenuItem(name);
        }
    }
}
#endif
