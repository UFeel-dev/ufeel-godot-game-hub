#if TOOLS
using GameHub.Common.Editor;
using GameHub.Horror.Editor;
using GameHub.RhythmGame.Editor;
using GameHub.Survivor.Editor;
using Godot;

namespace GameHub.Tools
{
    [Tool]
    public partial class GameHubTools : EditorPlugin
    {
        private static readonly (string Name, System.Action Run)[] Items =
        {
            ("Bake Sounds", GameSoundBaker.Bake),
            ("Bake Survivor Sounds", SurvivorSoundBaker.Bake),
            ("Bake Hush Sounds", HorrorSoundBaker.Bake),
            ("Add Rhythm Song", AddSongWindow.Open),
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
