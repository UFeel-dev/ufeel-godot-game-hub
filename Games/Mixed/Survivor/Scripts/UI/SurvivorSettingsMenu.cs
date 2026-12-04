using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorSettingsMenu : ISurvivorScreen
    {
        private readonly Control canvas;
        private readonly SettingsPanel panel;
        private readonly PointerInput mouse = new();

        public SurvivorSettingsMenu(UiKit kit, Node owner)
        {
            canvas = UiCanvas.Create("SurvivorSettingsMenu", owner, UiCanvas.PauseOrder);
            panel = new SettingsPanel(new GodotHubUi(kit, canvas));
            panel.Show();
        }

        public int? Tick(float deltaTime)
        {
            mouse.Tick();
            panel.Tick(deltaTime, mouse);
            return panel.IsVisible ? null : 0;
        }

        public void Close()
        {
            panel.Hide();
            canvas.GetParent().QueueFree();
        }
    }
}
