using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorStatsMenu : ISurvivorScreen
    {
        private const int BackAction = 1;
        private const float Padding = 40f;
        private const float TitleHeight = 60f;

        private readonly Control canvas;
        private readonly SurvivorStatsView view;
        private readonly KeyBar keyBar;
        private readonly PointerInput mouse = new();

        public SurvivorStatsMenu(UiKit kit, Node owner, SurvivorStatsSnapshot snapshot)
        {
            canvas = UiCanvas.Create("SurvivorStatsMenu", owner, UiCanvas.FullScreenGameOrder);
            Vector2 viewport = canvas.GetViewportRect().Size;
            Rect2 frame = UiBox.Centered(viewport, new Vector2(Mathf.Min(1500f, viewport.X * 0.94f), Mathf.Min(860f, viewport.Y * 0.86f)));
            Panel panel = kit.NewRounded("Panel", canvas, UiTheme.Fade(UiTheme.Backdrop, 0.94f), 20f);
            UiBox.Set(panel, frame);

            Label title = kit.NewText("Title", panel, UiTheme.Title, true, TextAlign.Left, UiTheme.Text);
            UiBox.Set(title, Padding + 12f, Padding, frame.Size.X - (2f * Padding), TitleHeight);
            title.Text = "Stats";

            const float top = Padding + TitleHeight + 12f;
            view = new SurvivorStatsView(kit, panel, new Rect2(Padding, top, frame.Size.X - (2f * Padding), frame.Size.Y - top - Padding), snapshot);

            keyBar = new KeyBar(kit, canvas);
            keyBar.Set(new[] { new KeyHint(SurvivorLocalization.Text("Back", "Retour"), BackAction, "Esc") });
            PointerInput.ShowCursor(true);
        }

        public int? Tick(float deltaTime)
        {
            mouse.Tick();
            view.Tick(deltaTime, mouse);
            if (!UiFocus.IsFree)
                return null;

            return keyBar.Clicked(mouse) == BackAction || MenuKeys.Back() ? 0 : null;
        }

        public void Close()
        {
            canvas.GetParent().QueueFree();
        }
    }
}
