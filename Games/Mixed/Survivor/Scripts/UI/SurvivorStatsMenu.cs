using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorStatsMenu
    {
        private readonly Control canvas;

        public SurvivorStatsMenu(UiKit kit, Node owner, SurvivorStatSnapshot snapshot)
        {
            canvas = UiCanvas.Create("SurvivorStatsMenu", owner, UiCanvas.FullScreenGameOrder);
            Vector2 viewport = canvas.GetViewportRect().Size;
            float panelWidth = Mathf.Min(720f, viewport.X * 0.9f);
            float panelHeight = Mathf.Min(600f, viewport.Y * 0.9f);
            Panel panel = kit.NewRounded("Panel", canvas, UiTheme.Backdrop, 18f);
            UiLayout.Place(panel, new Vector2(0.5f, 0.5f), Vector2.Zero, new Vector2(panelWidth, panelHeight));

            Label title = kit.NewText("Title", panel, UiTheme.Title, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(
                title,
                new Vector2(0.5f, 0f),
                new Vector2(0f, 20f),
                new Vector2(Mathf.Max(1f, panelWidth - 48f), 44f));
            title.Text = SurvivorLocalization.Text("STATS", "STATS");

            Label values = kit.NewText("Values", panel, UiTheme.Small, true, TextAlign.Left, UiTheme.Text);
            UiLayout.Place(
                values,
                new Vector2(0.5f, 0f),
                new Vector2(0f, 76f),
                new Vector2(Mathf.Max(1f, panelWidth - 64f), Mathf.Max(1f, panelHeight - 144f)));
            values.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            values.Text = string.Join("\n", SurvivorLocalization.StatLines(snapshot));

            Label backHint = kit.NewText("BackHint", panel, UiTheme.Tiny, true, TextAlign.Center, UiTheme.TextDim);
            UiLayout.Place(
                backHint,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -16f),
                new Vector2(Mathf.Max(1f, panelWidth - 48f), 24f));
            backHint.Text = SurvivorLocalization.Text(
                "ESC: BACK",
                "\u00c9CHAP: RETOUR");

            PointerInput.ShowCursor(false);
        }

        public bool Tick()
        {
            if (!UiFocus.IsFree)
                return false;

            return MenuKeys.Back();
        }

        public void Close()
        {
            canvas.GetParent().QueueFree();
            PointerInput.ShowCursor(false);
        }
    }
}
