using Godot;

namespace GameHub.Common
{
    public partial class PauseMenu : Node
    {
        private const int AfterEscapeHandlers = 1000;

        private readonly PointerInput mouse = new();

        private PauseScreen screen = null!;

        public override void _Ready()
        {
            ProcessPriority = AfterEscapeHandlers;
            Control canvas = UiCanvas.Create("Pause", this, UiCanvas.PauseOrder);
            screen = new PauseScreen(new GodotHubUi(UiKit.Shared, canvas));
        }

        public override void _ExitTree()
        {
            screen.Close();
        }

        public override void _Notification(int what)
        {
            if (what == NotificationApplicationFocusOut && !GamePause.HandleFocusLost())
                screen.OnFocusLost();
        }

        public override void _Process(double delta)
        {
            mouse.Tick();
            screen.Tick(GameTime.UnscaledDelta, mouse);
        }
    }
}
