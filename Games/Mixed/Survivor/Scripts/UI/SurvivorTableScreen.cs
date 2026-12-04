using System;
using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorTableScreen : ISurvivorScreen
    {
        public const int Back = -1;

        private const int ConfirmAction = 1;
        private const int BackAction = 2;
        private const float Padding = 40f;
        private const float TitleHeight = 60f;
        private const float SubtitleHeight = 30f;
        private const float TableGap = 16f;
        private const float FooterHeight = 64f;
        private const float RowHeight = 58f;

        private readonly Control canvas;
        private readonly UiTable table;
        private readonly Label info;
        private readonly Label footer;
        private readonly KeyBar keyBar;
        private readonly PointerInput mouse = new();
        private readonly Func<int, string>? describe;
        private int described = -1;

        public SurvivorTableScreen(
            UiKit kit,
            Node owner,
            string heading,
            string subtitle,
            IReadOnlyList<TableColumn> columns,
            IReadOnlyList<TableRow> rows,
            int selected,
            string confirmLabel,
            Vector2 maximumSize,
            Func<int, string>? describe = null)
        {
            this.describe = describe;
            canvas = UiCanvas.Create("SurvivorTableScreen", owner, UiCanvas.FullScreenGameOrder);
            Vector2 viewport = canvas.GetViewportRect().Size;
            float width = Mathf.Min(maximumSize.X, viewport.X * 0.94f);
            float headerHeight = TitleHeight + (subtitle.Length > 0 ? SubtitleHeight : 0f);
            float footerHeight = describe != null ? FooterHeight : 0f;
            float chrome = (2f * Padding) + headerHeight + TableGap + footerHeight;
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

            if (subtitle.Length > 0)
            {
                Label sub = kit.NewText("Subtitle", canvas, UiTheme.Small, false, TextAlign.Left, UiTheme.TextDim);
                UiBox.Set(sub, x + 12f, y + TitleHeight, innerWidth, SubtitleHeight);
                sub.Text = subtitle;
            }

            y += headerHeight + TableGap;
            table = new UiTable(kit, canvas, new Rect2(x, y, innerWidth, tableHeight), columns, RowHeight);
            table.SetRows(rows, selected);

            footer = kit.NewText("Footer", canvas, UiTheme.Small, false, TextAlign.Left, UiTheme.TextDim);
            footer.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            UiBox.Set(footer, x + 12f, y + tableHeight + 8f, innerWidth - 24f, Mathf.Max(1f, footerHeight - 8f));
            footer.Visible = describe != null;

            keyBar = new KeyBar(kit, canvas);
            keyBar.Set(new[]
            {
                new KeyHint(SurvivorLocalization.Text("Select", "Sélectionner"), 0, KeyHint.Up, KeyHint.Down),
                new KeyHint(confirmLabel, ConfirmAction, "Enter"),
                new KeyHint(SurvivorLocalization.Text("Back", "Retour"), BackAction, "Esc"),
            });
            Describe();
        }

        public int Selected => table.Selected;

        public void SetInfo(string text)
        {
            info.Text = text;
        }

        public void SetRows(IReadOnlyList<TableRow> rows)
        {
            table.SetRows(rows, table.Selected);
            described = -1;
            Describe();
        }

        public int? Tick(float deltaTime)
        {
            mouse.Tick();
            table.Tick(deltaTime);
            Describe();
            if (!UiFocus.IsFree)
                return null;

            int clicked = keyBar.Clicked(mouse);
            if (clicked == ConfirmAction)
                return table.Selected;
            if (clicked == BackAction)
                return Back;

            TableEvent result = table.HandleInput(deltaTime, mouse);
            return result.Action switch
            {
                TableAction.Confirmed => result.Row,
                TableAction.Back => Back,
                _ => null,
            };
        }

        public void Close()
        {
            canvas.GetParent().QueueFree();
        }

        private void Describe()
        {
            if (describe == null || described == table.Selected)
                return;

            described = table.Selected;
            footer.Text = describe(table.Selected);
        }
    }
}
