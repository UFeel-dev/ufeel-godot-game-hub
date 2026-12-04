using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorStatsPanel
    {
        private static readonly Color ButtonColor = new(0.1f, 0.15f, 0.13f);

        private readonly Panel panel;
        private readonly Control backButton;

        public SurvivorStatsPanel(UiKit kit, Control parent, Vector2 maximumSize, IReadOnlyList<string> lines)
        {
            float width = Mathf.Max(1f, Mathf.Min(720f, maximumSize.X));
            float height = Mathf.Max(1f, Mathf.Min(600f, maximumSize.Y));
            panel = kit.NewRounded("StatsPanel", parent, UiTheme.Backdrop, 18f);
            UiLayout.Place(panel, new Vector2(0.5f, 0.5f), Vector2.Zero, new Vector2(width, height));

            Label title = kit.NewText("Title", panel, UiTheme.Title, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(
                title,
                new Vector2(0.5f, 0f),
                new Vector2(0f, Mathf.Min(20f, height * 0.08f)),
                new Vector2(Mathf.Max(1f, width - 48f), Mathf.Min(42f, height * 0.16f)));
            title.Text = "STATS";

            float valuesTop = Mathf.Min(78f, height * 0.22f);
            Label values = kit.NewText("Values", panel, UiTheme.Small, true, TextAlign.Left, UiTheme.Text);
            UiLayout.Place(
                values,
                new Vector2(0.5f, 0f),
                new Vector2(0f, valuesTop),
                new Vector2(Mathf.Max(1f, width - 64f), Mathf.Max(1f, height - valuesTop - 72f)));
            values.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            values.Text = string.Join("\n", lines);

            backButton = kit.NewRounded("BackButton", panel, ButtonColor, 10f);
            UiLayout.Place(
                backButton,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -12f),
                new Vector2(Mathf.Max(1f, Mathf.Min(300f, width - 48f)), Mathf.Min(40f, height * 0.15f)));
            Label backLabel = kit.NewText("BackLabel", backButton, UiTheme.Tiny, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Stretch(backLabel, 8f);
            backLabel.Text = SurvivorLocalization.Text("BACK (ESC)", "RETOUR (ÉCHAP)");
        }

        public bool Visible
        {
            get => panel.Visible;
            set => panel.Visible = value;
        }

        public bool BackRequested(PointerInput mouse)
        {
            return (mouse.Pressed && mouse.IsOver(backButton)) || MenuKeys.Back();
        }
    }
}
