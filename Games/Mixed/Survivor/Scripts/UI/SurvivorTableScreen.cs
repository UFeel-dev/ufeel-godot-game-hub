using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorTableScreen : ISurvivorTableScreen
    {
        private const int ConfirmAction = 1;
        private const int BackAction = 2;
        private const float Padding = 40f;
        private const float TitleHeight = 60f;
        private const float TableGap = 16f;
        private const float RowHeight = 58f;

        private readonly Control canvas;
        private readonly UiTable table;
        private readonly Label info;
        private readonly KeyBar keyBar;
        private readonly PointerInput mouse = new();

        public SurvivorTableScreen(
            UiKit kit,
            Node owner,
            string heading,
            IReadOnlyList<TableColumn> columns,
            IReadOnlyList<TableRow> rows,
            int selected,
            string confirmLabel,
            Vector2 maximumSize)
        {
            canvas = UiCanvas.Create("SurvivorTableScreen", owner, UiCanvas.FullScreenGameOrder);
            Vector2 viewport = canvas.GetViewportRect().Size;
            float width = Mathf.Min(maximumSize.X, viewport.X * 0.94f);
            const float chrome = (2f * Padding) + TitleHeight + TableGap;
            float tableHeight = Mathf.Min(UiTable.HeightFor(rows.Count, RowHeight), Mathf.Min(maximumSize.Y, viewport.Y * 0.88f) - chrome);
            Rect2 frame = UiBox.Centered(viewport, new Vector2(width, chrome + tableHeight));

            Panel panel = kit.NewRounded("Panel", canvas, UiTheme.Fade(UiTheme.Backdrop, 0.94f), 20f);
            UiBox.Set(panel, frame);
            float x = frame.Position.X + Padding;
            float y = frame.Position.Y + Padding;
            float innerWidth = width - (2f * Padding);

            Label title = kit.NewText("Title", canvas, UiTheme.Title, true, TextAlign.Left, UiTheme.Text);
            UiBox.Set(title, x + 12f, y, innerWidth * 0.6f, TitleHeight);
            title.Text = heading;

            info = kit.NewText("Info", canvas, UiTheme.Heading, true, TextAlign.Right, UiTheme.Warning);
            UiBox.Set(info, x + (innerWidth * 0.4f), y, innerWidth * 0.6f, TitleHeight);

            y += TitleHeight + TableGap;
            table = new UiTable(kit, canvas, new Rect2(x, y, innerWidth, tableHeight), columns, RowHeight);
            table.SetRows(rows, selected);

            keyBar = new KeyBar(kit, canvas);
            keyBar.Set(new[]
            {
                new KeyHint(SurvivorLocalization.Text("Select", "Sélectionner"), 0, KeyHint.Up, KeyHint.Down),
                new KeyHint(confirmLabel, ConfirmAction, "Enter"),
                new KeyHint(SurvivorLocalization.Text("Back", "Retour"), BackAction, "Esc"),
            });
        }

        public int Selected => table.Selected;

        public void SetInfo(string text)
        {
            info.Text = text;
        }

        public void SetRows(IReadOnlyList<TableRow> rows)
        {
            table.SetRows(rows, table.Selected);
        }

        public int? Tick(float deltaTime)
        {
            mouse.Tick();
            table.Tick(deltaTime);
            if (!UiFocus.IsFree)
                return null;

            int clicked = keyBar.Clicked(mouse);
            if (clicked == ConfirmAction)
                return table.Selected;
            if (clicked == BackAction)
                return ISurvivorTableScreen.Back;

            TableEvent result = table.HandleInput(deltaTime, mouse);
            return result.Action switch
            {
                TableAction.Confirmed => result.Row,
                TableAction.Back => ISurvivorTableScreen.Back,
                _ => null,
            };
        }

        public void Close()
        {
            canvas.GetParent().QueueFree();
        }
    }
}
