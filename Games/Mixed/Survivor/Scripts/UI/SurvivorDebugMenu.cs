using System;
using System.Collections.Generic;
using System.Linq;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorDebugMenu : ISurvivorDebugScreen
    {
        public const int Closed = 0;

        private const Key ToggleKey = Key.F9;
        private const int ResumeAction = 1;
        private const float Padding = 36f;
        private const float SidebarWidth = 230f;
        private const float SidebarRowHeight = 50f;
        private const float ColumnGap = 32f;
        private const float HeadingHeight = 56f;
        private const float StatusHeight = 40f;
        private const float RowHeight = 52f;
        private const float GridGap = 18f;
        private const float ControlsWidth = 440f;
        private const int GridColumns = 5;
        private const int CoarseStep = 10;

        private static readonly KeyHint[] Hints =
        {
            new("Category", 0, "Tab"),
            new("Select", 0, KeyHint.Up, KeyHint.Down),
            new("Adjust", 0, KeyHint.Left, KeyHint.Right),
            new("Faster", 0, "Shift"),
            new("Run", 0, "Enter"),
            new("Close", ResumeAction, "Esc"),
        };

        private readonly IReadOnlyList<SurvivorDebugCategory> categories;
        private readonly SurvivorSounds sounds;
        private readonly UiKit kit;
        private readonly Control canvas;
        private readonly Scrim scrim;
        private readonly UiTable sidebar;
        private readonly Label heading;
        private readonly Label status;
        private readonly KeyBar keys;
        private readonly PointerInput mouse = new();
        private readonly Rect2 contentArea;

        private Control? content;
        private UiTable? table;
        private UiChipGrid? grid;
        private int category;
        private int buttonFocus;
        private int focusedRow = -1;
        private int? marked;

        public SurvivorDebugMenu(UiKit kit, Node owner, SurvivorSounds sounds, IReadOnlyList<SurvivorDebugCategory> categories, int tab, int row)
        {
            this.sounds = sounds;
            ArgumentNullException.ThrowIfNull(kit);
            ArgumentNullException.ThrowIfNull(categories);
            if (categories.Count == 0 || categories.Any(entry => entry.Rows.Count == 0 && entry.Grid == null))
                throw new ArgumentException("Every debug category needs rows or a grid.", nameof(categories));

            this.kit = kit;
            this.categories = categories;
            canvas = UiCanvas.Create("SurvivorDebugMenu", owner, UiCanvas.FullScreenGameOrder);
            scrim = new Scrim(kit, canvas, 0.6f);
            scrim.Show(true, Fader.DefaultSeconds);

            Vector2 viewport = canvas.GetViewportRect().Size;
            Rect2 frame = UiBox.Centered(viewport, new Vector2(Mathf.Min(1640f, viewport.X * 0.95f), Mathf.Min(960f, viewport.Y * 0.88f)));
            Panel panel = kit.NewRounded("Panel", canvas, UiTheme.Backdrop, 20f);
            UiBox.Set(panel, frame);

            Label title = kit.NewText("Title", canvas, UiTheme.Title, true, TextAlign.Left, UiTheme.Text);
            UiBox.Set(title, frame.Position.X + Padding + 12f, frame.Position.Y + Padding, SidebarWidth, HeadingHeight);
            title.Text = "Debug";

            float listTop = frame.Position.Y + Padding + HeadingHeight + 12f;
            sidebar = new UiTable(
                kit,
                canvas,
                new Rect2(frame.Position.X + Padding, listTop, SidebarWidth, frame.Size.Y - (listTop - frame.Position.Y) - Padding),
                new[] { new TableColumn(string.Empty) },
                SidebarRowHeight,
                showHeader: false) { HasFocus = false, AllowBack = false, PlaysSounds = false };

            float contentX = frame.Position.X + Padding + SidebarWidth + ColumnGap;
            float contentWidth = frame.End.X - Padding - contentX;
            heading = kit.NewText("Heading", canvas, UiTheme.Heading, true, TextAlign.Left, UiTheme.Text);
            UiBox.Set(heading, contentX + 12f, frame.Position.Y + Padding, contentWidth, HeadingHeight);
            float contentTop = frame.Position.Y + Padding + HeadingHeight + 12f;
            contentArea = new Rect2(contentX, contentTop, contentWidth, frame.End.Y - Padding - StatusHeight - contentTop);

            status = kit.NewText("Status", canvas, UiTheme.Small, false, TextAlign.Left, UiTheme.Accent);
            UiBox.Set(status, contentX + 12f, frame.End.Y - Padding - StatusHeight + 8f, contentWidth - 24f, StatusHeight);

            keys = new KeyBar(kit, canvas);
            keys.Set(Hints);
            ShowCategory(Math.Clamp(tab, 0, categories.Count - 1), row);
        }

        public int Tab => category;

        public int Row => table?.Selected ?? 0;

        public Action? Pending { get; private set; }

        private SurvivorDebugCategory Current => categories[category];

        public int? Tick(float deltaTime)
        {
            mouse.Tick();
            scrim.Tick(deltaTime);
            sidebar.Tick(deltaTime);
            table?.Tick(deltaTime);
            grid?.Tick(deltaTime);
            if (!UiFocus.IsFree)
                return null;

            if (FrameInput.KeyDown(ToggleKey) || keys.Clicked(mouse) == ResumeAction || MenuKeys.Back())
            {
                GameSounds.Play(SoundCue.MenuBack);
                return Closed;
            }

            if (FrameInput.KeyDown(Key.Tab))
            {
                int step = FrameInput.KeyHeld(Key.Shift) ? categories.Count - 1 : 1;
                GameSounds.Play(SoundCue.MenuMove);
                ShowCategory((category + step) % categories.Count, 0);
                return null;
            }

            TableEvent side = sidebar.HandleInput(deltaTime, mouse);
            sidebar.HasFocus = false;
            if (side.Action == TableAction.Confirmed && side.Row != category)
            {
                GameSounds.Play(SoundCue.MenuMove);
                ShowCategory(side.Row, 0);
                return null;
            }

            if (grid != null && HandleGrid(deltaTime))
                return null;

            return table == null ? null : HandleTable(deltaTime);
        }

        public void Close()
        {
            canvas.GetParent().QueueFree();
        }

        private static string OnOff(bool value) => value ? "On" : "Off";

        private bool HandleGrid(float deltaTime)
        {
            TableEvent result = grid!.HandleInput(deltaTime, mouse);
            switch (result.Action)
            {
                case TableAction.Moved when result.FromPointer && table != null:
                    table.HasFocus = false;
                    return true;
                case TableAction.ExitUp when table != null:
                    grid.HasFocus = false;
                    grid.Paint();
                    table.HasFocus = true;
                    table.Select(table.Count - 1);
                    return true;
                case TableAction.Confirmed when Current.Pick != null:
                    if (table != null)
                        table.HasFocus = false;

                    marked = result.Row;
                    grid.Marked = marked;
                    grid.Paint();
                    Report(Current.Pick(result.Row));
                    return true;
                default:
                    return false;
            }
        }

        private int? HandleTable(float deltaTime)
        {
            TableEvent result = table!.HandleInput(deltaTime, mouse);
            if (result.Action == TableAction.None)
                return null;

            if (result.FromPointer && grid != null && result.Action == TableAction.Moved)
            {
                grid.HasFocus = false;
                grid.Paint();
            }

            if (result.Action == TableAction.ExitDown && grid != null)
            {
                table.HasFocus = false;
                grid.HasFocus = true;
                grid.Paint();
                return null;
            }

            if (table.Selected != focusedRow)
            {
                focusedRow = table.Selected;
                buttonFocus = 0;
                Refresh();
            }

            SurvivorDebugRow row = Current.Rows[result.Row];
            if (!row.IsEnabled() || result.Action == TableAction.Moved)
                return null;

            int amount = MenuKeys.Fine() ? CoarseStep : 1;
            switch (row.Kind)
            {
                case SurvivorDebugRowKind.Toggle when !result.FromPointer || result.Column >= 0:
                    row.Set!(!row.Get!());
                    Report($"{row.Label} {OnOff(row.Get!()).ToLowerInvariant()}");
                    break;
                case SurvivorDebugRowKind.Stepper when result.Action == TableAction.Decrease:
                    Report(row.Adjust!(-amount));
                    break;
                case SurvivorDebugRowKind.Stepper when result.Action == TableAction.Increase || (result.Action == TableAction.Confirmed && !result.FromPointer):
                    Report(row.Adjust!(amount));
                    break;
                case SurvivorDebugRowKind.Buttons when result.Action is TableAction.Decrease or TableAction.Increase:
                    int count = row.Buttons.Count;
                    buttonFocus = (buttonFocus + (result.Action == TableAction.Increase ? 1 : count - 1)) % count;
                    GameSounds.Play(SoundCue.MenuMove);
                    Refresh();
                    break;
                case SurvivorDebugRowKind.Buttons when result.Action == TableAction.Button:
                    return Press(row.Buttons[result.Button]);
                case SurvivorDebugRowKind.Buttons when result.Action == TableAction.Confirmed && !result.FromPointer:
                    return Press(row.Buttons[Math.Min(buttonFocus, row.Buttons.Count - 1)]);
            }

            return null;
        }

        private int? Press(SurvivorDebugButton button)
        {
            if (button.IsEnabled?.Invoke() == false)
            {
                sounds.Denied();
                return null;
            }

            GameSounds.Play(SoundCue.MenuConfirm);
            if (button.Resume != null)
            {
                Pending = button.Resume;
                return Closed;
            }

            Report(button.Run!());
            return null;
        }

        private void Report(string text)
        {
            status.Text = text;
            Refresh();
        }

        private void ShowCategory(int index, int row)
        {
            category = index;
            focusedRow = -1;
            buttonFocus = 0;
            heading.Text = Current.Name;
            List<TableRow> names = new();
            for (int i = 0; i < categories.Count; i++)
            {
                bool active = i == category;
                names.Add(new TableRow(new[] { TableCell.Plain(categories[i].Name, (active ? UiTheme.Accent : UiTheme.TextDim).ToRgba(), active) }));
            }

            sidebar.SetRows(names, category);
            content?.QueueFree();
            content = UiKit.NewRect("Content", canvas);
            UiBox.Set(content, contentArea);
            table = null;
            grid = null;
            float tableHeight = contentArea.Size.Y;
            if (Current.Grid != null)
                tableHeight = Current.Rows.Count == 0 ? 0f : Mathf.Min(UiTable.HeightFor(Current.Rows.Count, RowHeight), contentArea.Size.Y * 0.4f);

            if (Current.Rows.Count > 0)
            {
                table = new UiTable(
                    kit,
                    content,
                    new Rect2(0f, 0f, contentArea.Size.X, tableHeight),
                    new TableColumn[]
                    {
                        new("Action"),
                        new("Value", Weight: 0.8f),
                        new("Controls", ControlsWidth, Align: TextAlign.Right),
                    },
                    RowHeight) { AllowBack = false, Wraps = Current.Grid == null, PlaysSounds = true };
                table.SetRows(Rows(), row);
            }

            if (Current.Grid != null)
            {
                float top = tableHeight > 0f ? tableHeight + GridGap : 0f;
                grid = new UiChipGrid(kit, content, new Rect2(0f, top, contentArea.Size.X, contentArea.Size.Y - top), Current.Grid, GridColumns)
                {
                    HasFocus = table == null,
                    Marked = marked,
                };
                grid.Paint();
            }
        }

        private void Refresh()
        {
            if (table == null)
                return;

            List<TableRow> rows = Rows();
            for (int i = 0; i < rows.Count; i++)
                table.SetRow(i, rows[i]);
        }

        private List<TableRow> Rows()
        {
            List<TableRow> rows = new();
            int selected = table?.Selected ?? -1;
            for (int i = 0; i < Current.Rows.Count; i++)
            {
                SurvivorDebugRow row = Current.Rows[i];
                bool enabled = row.IsEnabled();
                TableCell controls = row.Kind switch
                {
                    SurvivorDebugRowKind.Toggle => TableCell.Switch(row.Get!(), OnOff(row.Get!())),
                    SurvivorDebugRowKind.Stepper => TableCell.Stepper(row.Current!()),
                    SurvivorDebugRowKind.Buttons => TableCell.Buttons(
                        row.Buttons.Select(button => button.Label).ToArray(),
                        i == selected ? buttonFocus : -1,
                        row.Buttons.Select(button => button.IsEnabled?.Invoke() == false).ToArray()),
                    _ => TableCell.Empty,
                };
                rows.Add(new TableRow(
                    new[]
                    {
                        TableCell.Plain(row.Label),
                        TableCell.Plain(row.Value?.Invoke() ?? string.Empty, UiTheme.TextDim.ToRgba()),
                        controls,
                    },
                    enabled));
            }

            return rows;
        }
    }
}
