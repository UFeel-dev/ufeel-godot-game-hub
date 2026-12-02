using Godot;

namespace GameHub.Common
{
    public sealed partial class UFeelScreens : Node
    {
        private readonly PointerInput mouse = new();

        private UFeelOverlay overlay = null!;

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;
            UiKit kit = UiKit.Shared;
            Control canvas = UiCanvas.Create("UFeelScreens", this, UiCanvas.SystemOrder);
            overlay = new UFeelOverlay(new GodotHubUi(kit, canvas), new GodotUFeelViews(kit, canvas));
            overlay.Start();
        }

        public override void _ExitTree()
        {
            overlay.Stop();
        }

        public override void _Process(double delta)
        {
            mouse.Tick();
            overlay.Tick(GameTime.UnscaledDelta, mouse);
        }
    }
}
