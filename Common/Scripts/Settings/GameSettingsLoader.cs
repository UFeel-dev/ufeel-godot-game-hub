using Godot;

namespace GameHub.Common
{
    public sealed partial class GameSettingsLoader : Node
    {
        public override void _Ready()
        {
            GameSettings.Apply();
        }

        public override void _ExitTree()
        {
            UserPrefs.Save();
        }
    }
}
