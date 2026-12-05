using System;
using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    public sealed class UiTable
    {
        public const float HeaderHeight = 34f;

        private const float CellPadding = 12f;
        private const float RepeatDelay = 0.35f;
        private const float RepeatInterval = 0.07f;
        private const float AnimationSpeed = 18f;
        private const float BarWidth = 3f;
        private const float HoverStrength = 0.6f;
        private const float ScrollbarWidth = 4f;
        private const float ScrollbarGap = 6f;

        private readonly List<RowView> views = new();
        private readonly List<TableRow> rows = new();
        private readonly TextureRect scrollTrack;
        private readonly TextureRect scrollThumb;
        private readonly float listTop;
        private readonly float rowHeight;

        private int windowStart;
        private int repeatDirection;
        private float repeatTimer;
        private PointerInput? pointer;

        public UiTable(UiKit kit, Control parent, Rect2 area, IReadOnlyList<TableColumn> columns, float rowHeight, bool showHeader = true)
        {
            ArgumentNullException.ThrowIfNull(kit);
            ArgumentNullException.ThrowIfNull(columns);
            this.rowHeight = rowHeight;
            Root = UiKit.NewRect("Table", parent);
            UiBox.Set(Root, area);

            float width = area.Size.X - ScrollbarWidth - ScrollbarGap;
            (float[] x, float[] widths) = Layout(columns, width);
            if (showHeader)
            {
                for (int i = 0; i < columns.Count; i++)
                {
                    Label header = kit.NewText("Header", Root, UiTheme.Tiny, true, Vertical(columns[i].Align), UiTheme.TextFaint);
                    UiBox.Set(header, x[i] + CellPadding, 0f, Mathf.Max(1f, widths[i] - (2f * CellPadding)), HeaderHeight);
                    header.Text = columns[i].Header.ToUpperInvariant();
                }

                TextureRect line = kit.NewSolid("HeaderLine", Root, UiTheme.Line);
                UiBox.Set(line, 0f, HeaderHeight - 1f, width, 1f);
                listTop = HeaderHeight;
            }

            VisibleRows = Math.Max(1, Mathf.FloorToInt((area.Size.Y - listTop + 0.5f) / rowHeight));
            for (int i = 0; i < VisibleRows; i++)
                views.Add(new RowView(kit, Root, listTop + (i * rowHeight), rowHeight, width, x, widths, columns));

            scrollTrack = kit.NewSolid("ScrollTrack", Root, UiTheme.Line);
            UiBox.Set(scrollTrack, area.Size.X - ScrollbarWidth, listTop, ScrollbarWidth, VisibleRows * rowHeight);
            scrollThumb = kit.NewSolid("ScrollThumb", scrollTrack, UiTheme.TextFaint);
        }

        public Control Root { get; }

        public int VisibleRows { get; }

        public int Count => rows.Count;

        public int Selected { get; private set; }

        public bool Interactive { get; set; } = true;

        public bool HasFocus { get; set; } = true;

        public bool AllowBack { get; set; } = true;

        public bool Wraps { get; set; } = true;

        public bool PlaysSounds { get; set; } = true;

        public static float HeightFor(int rowCount, float rowHeight, bool showHeader = true)
        {
            return (showHeader ? HeaderHeight : 0f) + (rowCount * rowHeight);
        }

        public void SetRows(IReadOnlyList<TableRow> source, int selected)
        {
            ArgumentNullException.ThrowIfNull(source);
            rows.Clear();
            rows.AddRange(source);
            Selected = rows.Count == 0 ? 0 : Math.Clamp(selected, 0, rows.Count - 1);
            windowStart = Math.Clamp(windowStart, 0, Math.Max(0, rows.Count - VisibleRows));
            Refresh(true);
        }

        public void SetRow(int index, TableRow row)
        {
            rows[index] = row;
            Refresh(false);
        }

        public void Select(int index)
        {
            if (rows.Count == 0)
                return;

            Selected = Math.Clamp(index, 0, rows.Count - 1);
            Refresh(false);
        }

        public TableEvent HandleInput(float deltaTime, PointerInput mouse)
        {
            ArgumentNullException.ThrowIfNull(mouse);
            pointer = mouse;
            if (rows.Count == 0)
                return default;

            if (!Interactive)
            {
                if (mouse.Scroll != 0f && mouse.IsOver(Root))
                    Scroll(mouse.Scroll > 0f ? -1 : 1);

                return default;
            }

            TableEvent result = ReadInput(deltaTime, mouse);
            Feedback(result.Action);
            return result;
        }

        public void Tick(float deltaTime)
        {
            float blend = 1f - Mathf.Exp(-AnimationSpeed * deltaTime);
            for (int i = 0; i < views.Count; i++)
                views[i].Animate(Interactive && HasFocus && windowStart + i == Selected, IsHovered(views[i]), blend, deltaTime, pointer);
        }

        private static (float[] X, float[] Widths) Layout(IReadOnlyList<TableColumn> columns, float width)
        {
            float fixedWidth = 0f;
            float weights = 0f;
            foreach (TableColumn column in columns)
            {
                if (column.Width > 0f)
                    fixedWidth += column.Width;
                else
                    weights += column.Weight;
            }

            float flexible = Mathf.Max(0f, width - fixedWidth);
            float[] x = new float[columns.Count];
            float[] widths = new float[columns.Count];
            float cursor = 0f;
            for (int i = 0; i < columns.Count; i++)
            {
                widths[i] = columns[i].Width > 0f ? columns[i].Width : flexible * columns[i].Weight / Mathf.Max(0.0001f, weights);
                x[i] = cursor;
                cursor += widths[i];
            }

            return (x, widths);
        }

        private static TextAlign Vertical(TextAlign align)
        {
            return align switch
            {
                TextAlign.Center or TextAlign.Top or TextAlign.Bottom => TextAlign.Center,
                TextAlign.Right or TextAlign.TopRight or TextAlign.BottomRight => TextAlign.Right,
                _ => TextAlign.Left,
            };
        }

        private TableEvent ReadInput(float deltaTime, PointerInput mouse)
        {
            if (mouse.Scroll != 0f && mouse.IsOver(Root))
            {
                Scroll(mouse.Scroll > 0f ? -1 : 1);
                return default;
            }

            for (int i = 0; i < views.Count && windowStart + i < rows.Count; i++)
            {
                RowView view = views[i];
                if (!mouse.IsOver(view.Root))
                    continue;

                int index = windowStart + i;
                if (mouse.Pressed)
                {
                    HasFocus = true;
                    Selected = index;
                    Refresh(false);
                    (int column, int button) = view.ButtonAt(mouse);
                    if (column < 0)
                        return new TableEvent(TableAction.Confirmed, index, fromPointer: true);

                    TableAction action = rows[index].Cells[column].Kind switch
                    {
                        TableCellKind.Stepper => button == 0 ? TableAction.Decrease : TableAction.Increase,
                        TableCellKind.Switch => TableAction.Confirmed,
                        _ => TableAction.Button,
                    };
                    return new TableEvent(action, index, column, button, true);
                }

                if (mouse.Moved && (Selected != index || !HasFocus))
                {
                    HasFocus = true;
                    Selected = index;
                    Refresh(false);
                    return new TableEvent(TableAction.Moved, index, fromPointer: true);
                }

                break;
            }

            if (!HasFocus)
                return default;

            if (AllowBack && MenuKeys.Back())
                return new TableEvent(TableAction.Back, Selected);

            if (MenuKeys.Confirm() || FrameInput.KeyDown(Key.Space))
                return new TableEvent(TableAction.Confirmed, Selected);

            int direction = Direction();
            if (direction == 0)
            {
                repeatDirection = 0;
                return default;
            }

            if (direction != repeatDirection)
            {
                repeatDirection = direction;
                repeatTimer = RepeatDelay;
                return Apply(direction);
            }

            repeatTimer -= deltaTime;
            if (repeatTimer > 0f)
                return default;

            repeatTimer = RepeatInterval;
            return Apply(direction);
        }

        private static int Direction()
        {
            if (MenuKeys.Up(true))
                return 1;
            if (MenuKeys.Down(true))
                return 2;
            if (MenuKeys.Left())
                return 3;
            return MenuKeys.Right() ? 4 : 0;
        }

        private TableEvent Apply(int direction)
        {
            return direction switch
            {
                1 => Move(-1),
                2 => Move(1),
                3 => new TableEvent(TableAction.Decrease, Selected),
                _ => new TableEvent(TableAction.Increase, Selected),
            };
        }

        private TableEvent Move(int step)
        {
            int next = Selected + step;
            if (!Wraps && (next < 0 || next >= rows.Count))
                return new TableEvent(next < 0 ? TableAction.ExitUp : TableAction.ExitDown, Selected);

            if (rows.Count < 2)
                return default;

            Selected = (next + rows.Count) % rows.Count;
            Refresh(false);
            return new TableEvent(TableAction.Moved, Selected);
        }

        private void Scroll(int step)
        {
            int maximum = Math.Max(0, rows.Count - VisibleRows);
            windowStart = Math.Clamp(windowStart + step, 0, maximum);
            Selected = Math.Clamp(Selected, windowStart, windowStart + VisibleRows - 1);
            Refresh(false, keepWindow: true);
        }

        private void Feedback(TableAction action)
        {
            if (!PlaysSounds)
                return;

            switch (action)
            {
                case TableAction.Moved:
                    GameSounds.Play(SoundCue.MenuMove);
                    break;
                case TableAction.Back:
                    GameSounds.Play(SoundCue.MenuBack);
                    break;
            }
        }

        private bool IsHovered(RowView view)
        {
            return Interactive && pointer != null && Input.MouseMode == Input.MouseModeEnum.Visible && pointer.IsOver(view.Root);
        }

        private void Refresh(bool snap, bool keepWindow = false)
        {
            if (!keepWindow)
            {
                if (Selected < windowStart)
                    windowStart = Selected;
                else if (Selected >= windowStart + VisibleRows)
                    windowStart = Selected - VisibleRows + 1;
            }

            for (int i = 0; i < views.Count; i++)
            {
                int index = windowStart + i;
                views[i].Bind(index < rows.Count ? rows[index] : null, index);
                if (snap)
                    views[i].Animate(Interactive && HasFocus && index == Selected, IsHovered(views[i]), 1f, 0f, pointer);
            }

            bool scrolls = rows.Count > VisibleRows;
            scrollTrack.Visible = scrolls;
            if (!scrolls)
                return;

            float trackHeight = VisibleRows * rowHeight;
            float thumbHeight = Mathf.Max(24f, trackHeight * VisibleRows / rows.Count);
            float progress = (float)windowStart / (rows.Count - VisibleRows);
            UiBox.Set(scrollThumb, 0f, (trackHeight - thumbHeight) * progress, ScrollbarWidth, thumbHeight);
        }

        private sealed class RowView
        {
            private readonly TextureRect stripe;
            private readonly TextureRect highlight;
            private readonly TextureRect bar;
            private readonly CellView[] cells;
            private float selection;
            private float hover;
            private bool enabled = true;

            public RowView(UiKit kit, Control parent, float top, float height, float width, float[] x, float[] widths, IReadOnlyList<TableColumn> columns)
            {
                Root = UiKit.NewRect("Row", parent);
                UiBox.Set(Root, 0f, top, width, height);
                stripe = kit.NewSolid("Stripe", Root, UiTheme.Clear);
                UiBox.Set(stripe, 0f, 0f, width, height);
                highlight = kit.NewSolid("Highlight", Root, UiTheme.Clear);
                UiBox.Set(highlight, 0f, 0f, width, height);
                bar = kit.NewSolid("Bar", Root, UiTheme.Clear);
                UiBox.Set(bar, 0f, 6f, BarWidth, height - 12f);

                cells = new CellView[columns.Count];
                for (int i = 0; i < columns.Count; i++)
                    cells[i] = new CellView(kit, Root, new Rect2(x[i] + CellPadding, 0f, Mathf.Max(1f, widths[i] - (2f * CellPadding)), height), columns[i].Align);
            }

            public Control Root { get; }

            public void Bind(TableRow? row, int index)
            {
                Root.Visible = row != null;
                if (row == null)
                    return;

                enabled = row.Enabled;
                stripe.SelfModulate = index % 2 == 0 ? UiTheme.Fade(UiTheme.Text, 0.025f) : UiTheme.Clear;
                for (int i = 0; i < cells.Length; i++)
                    cells[i].Bind(i < row.Cells.Count ? row.Cells[i] : TableCell.Empty, enabled);
            }

            public void Animate(bool isSelected, bool isHovered, float blend, float deltaTime, PointerInput? mouse)
            {
                selection = Mathf.Lerp(selection, isSelected ? 1f : 0f, blend);
                hover = Mathf.Lerp(hover, isHovered ? 1f : 0f, blend);
                Color accent = enabled ? UiTheme.Accent : UiTheme.TextFaint;
                highlight.SelfModulate = UiTheme.Fade(accent, 0.08f * Mathf.Max(selection, hover * HoverStrength));
                bar.SelfModulate = UiTheme.Fade(accent, selection);
                foreach (CellView cell in cells)
                    cell.Tick(deltaTime, mouse);
            }

            public (int Column, int Button) ButtonAt(PointerInput mouse)
            {
                for (int i = 0; i < cells.Length; i++)
                {
                    int button = cells[i].ButtonAt(mouse);
                    if (button >= 0)
                        return (i, button);
                }

                return (-1, -1);
            }
        }

        private sealed class CellView
        {
            private const float IconSize = 22f;
            private const float PipSize = 10f;
            private const float PipGap = 5f;
            private const float ButtonGap = 6f;
            private const float MinimumButtonWidth = 52f;
            private const float StepperButtonWidth = 38f;
            private const float StepperWidth = 220f;
            private const float SwitchWidth = 46f;
            private const float SwitchHeight = 24f;
            private const float BarHeight = 6f;
            private const float BarValueWidth = 76f;

            private static readonly string[] StepperLabels = { "-", "+" };

            private readonly UiKit kit;
            private readonly Control root;
            private readonly Vector2 size;
            private readonly TextAlign align;
            private readonly Label label;
            private readonly List<TextureRect> pips = new();
            private readonly List<UiButton> buttons = new();
            private TextureRect? icon;
            private TextureRect? barTrack;
            private TextureRect? barFill;
            private Panel? switchTrack;
            private TextureRect? switchKnob;
            private TableCellKind kind;
            private int activeButtons;

            public CellView(UiKit kit, Control parent, Rect2 area, TextAlign align)
            {
                this.kit = kit;
                this.align = align;
                size = area.Size;
                root = UiKit.NewRect("Cell", parent);
                UiBox.Set(root, area);
                label = kit.NewText("Text", root, UiTheme.Small, false, Vertical(align), UiTheme.Text);
            }

            public void Bind(TableCell cell, bool enabled)
            {
                kind = cell.Kind;
                label.Visible = true;
                kit.ApplyFont(label, cell.Bold);
                label.Text = cell.Content;
                Color text = cell.Kind == TableCellKind.Text && cell.Tint is Rgba tint ? tint.ToColor() : UiTheme.Text;
                label.SelfModulate = enabled ? text : text.Lerp(UiTheme.TextFaint, 0.85f);
                UiKit.SetAlignment(label, Vertical(align));
                UiBox.Set(label, 0f, 0f, size.X, size.Y);
                if (icon != null)
                    icon.Visible = false;
                foreach (TextureRect pip in pips)
                    pip.Visible = false;
                if (barTrack != null)
                    barTrack.Visible = false;
                if (switchTrack != null)
                    switchTrack.Visible = false;
                foreach (UiButton button in buttons)
                    button.Visible = false;
                activeButtons = 0;

                switch (cell.Kind)
                {
                    case TableCellKind.Icon:
                        BindIcon(cell, enabled);
                        break;
                    case TableCellKind.Pips:
                        BindPips(cell, enabled);
                        break;
                    case TableCellKind.Bar:
                        BindBar(cell, enabled);
                        break;
                    case TableCellKind.Buttons:
                        label.Visible = false;
                        BindButtons(cell.Labels, enabled);
                        for (int i = 0; i < cell.Labels.Count; i++)
                        {
                            buttons[i].Active = i == cell.Active;
                            buttons[i].Enabled = enabled && (i >= cell.Disabled.Count || !cell.Disabled[i]);
                        }

                        break;
                    case TableCellKind.Stepper:
                        BindStepper(enabled);
                        break;
                    case TableCellKind.Switch:
                        BindSwitch(cell, enabled);
                        break;
                }
            }

            public int ButtonAt(PointerInput mouse)
            {
                if (kind == TableCellKind.Switch)
                    return switchTrack != null && switchTrack.Visible && mouse.IsOver(switchTrack) ? 0 : -1;

                for (int i = 0; i < activeButtons; i++)
                {
                    if (buttons[i].IsHovered(mouse))
                        return i;
                }

                return -1;
            }

            public void Tick(float deltaTime, PointerInput? mouse)
            {
                for (int i = 0; i < activeButtons; i++)
                    buttons[i].Tick(deltaTime, mouse);
            }

            private float StartX(float contentWidth)
            {
                return Vertical(align) switch
                {
                    TextAlign.Center => (size.X - contentWidth) / 2f,
                    TextAlign.Right => size.X - contentWidth,
                    _ => 0f,
                };
            }

            private void BindIcon(TableCell cell, bool enabled)
            {
                icon ??= UiKit.NewImage("Icon", root, kit.Sprites.Solid, UiTheme.Text);
                icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
                icon.Visible = true;
                icon.Texture = kit.Sprites.Icon(cell.Icon);
                Color tint = cell.Tint?.ToColor() ?? UiTheme.TextDim;
                icon.SelfModulate = enabled ? tint : tint.Lerp(UiTheme.TextFaint, 0.6f);
                UiBox.Set(icon, 0f, (size.Y - IconSize) / 2f, IconSize, IconSize);
                UiKit.SetAlignment(label, TextAlign.Left);
                UiBox.Set(label, IconSize + 10f, 0f, Mathf.Max(1f, size.X - IconSize - 10f), size.Y);
            }

            private void BindPips(TableCell cell, bool enabled)
            {
                while (pips.Count < cell.Total)
                    pips.Add(UiKit.NewImage("Pip", root, kit.Sprites.Circle, UiTheme.Text));

                float pipsWidth = (cell.Total * (PipSize + PipGap)) - PipGap;
                float textWidth = cell.Content.Length > 0 ? UiKit.Measure(label, cell.Content).X + 10f : 0f;
                float x = StartX(pipsWidth + textWidth);
                Color tint = cell.Tint?.ToColor() ?? UiTheme.Accent;
                for (int i = 0; i < cell.Total; i++)
                {
                    pips[i].Visible = true;
                    pips[i].SelfModulate = i < cell.Filled && enabled ? tint : UiTheme.Fade(UiTheme.Text, i < cell.Filled ? 0.35f : 0.12f);
                    UiBox.Set(pips[i], x + (i * (PipSize + PipGap)), (size.Y - PipSize) / 2f, PipSize, PipSize);
                }

                UiKit.SetAlignment(label, TextAlign.Left);
                UiBox.Set(label, x + pipsWidth + 10f, 0f, Mathf.Max(1f, textWidth), size.Y);
            }

            private void BindBar(TableCell cell, bool enabled)
            {
                barTrack ??= kit.NewSolid("BarTrack", root, UiTheme.Line);
                barFill ??= kit.NewSolid("BarFill", barTrack, UiTheme.Accent);
                barTrack.Visible = true;
                float trackWidth = Mathf.Max(1f, size.X - BarValueWidth - 8f);
                UiBox.Set(barTrack, 0f, (size.Y - BarHeight) / 2f, trackWidth, BarHeight);
                UiBox.Set(barFill, 0f, 0f, trackWidth * cell.Ratio, BarHeight);
                Color tint = cell.Tint?.ToColor() ?? UiTheme.Accent;
                barFill.SelfModulate = enabled ? tint : UiTheme.TextFaint;
                UiKit.SetAlignment(label, TextAlign.Right);
                UiBox.Set(label, size.X - BarValueWidth, 0f, BarValueWidth, size.Y);
            }

            private void BindButtons(IReadOnlyList<string> labels, bool enabled)
            {
                while (buttons.Count < labels.Count)
                    buttons.Add(new UiButton(kit, root, string.Empty));

                activeButtons = labels.Count;
                float height = Mathf.Min(34f, size.Y - 12f);
                float[] widths = new float[labels.Count];
                float total = -ButtonGap;
                for (int i = 0; i < labels.Count; i++)
                {
                    buttons[i].Text = labels[i];
                    widths[i] = Mathf.Max(MinimumButtonWidth, buttons[i].PreferredWidth());
                    total += widths[i] + ButtonGap;
                }

                float x = StartX(total);
                for (int i = 0; i < labels.Count; i++)
                {
                    UiButton button = buttons[i];
                    button.Visible = true;
                    button.Enabled = enabled;
                    button.Active = false;
                    UiBox.Set(button.Root, x, (size.Y - height) / 2f, widths[i], height);
                    x += widths[i] + ButtonGap;
                }
            }

            private void BindStepper(bool enabled)
            {
                BindButtons(StepperLabels, enabled);
                float width = Mathf.Min(size.X, StepperWidth);
                float x = StartX(width);
                float height = Mathf.Min(34f, size.Y - 12f);
                UiBox.Set(buttons[0].Root, x, (size.Y - height) / 2f, StepperButtonWidth, height);
                UiBox.Set(buttons[1].Root, x + width - StepperButtonWidth, (size.Y - height) / 2f, StepperButtonWidth, height);
                UiKit.SetAlignment(label, TextAlign.Center);
                UiBox.Set(label, x + StepperButtonWidth, 0f, Mathf.Max(1f, width - (2f * StepperButtonWidth)), size.Y);
                kit.ApplyFont(label, true);
            }

            private void BindSwitch(TableCell cell, bool enabled)
            {
                switchTrack ??= kit.NewRounded("Switch", root, UiTheme.Line, SwitchHeight / 2f);
                switchKnob ??= UiKit.NewImage("Knob", switchTrack, kit.Sprites.Circle, UiTheme.Text);
                switchTrack.Visible = true;
                float textWidth = UiKit.Measure(label, cell.Content).X;
                float x = StartX(SwitchWidth + 10f + textWidth);
                UiBox.Set(switchTrack, x, (size.Y - SwitchHeight) / 2f, SwitchWidth, SwitchHeight);
                const float knob = SwitchHeight - 6f;
                UiBox.Set(switchKnob, cell.On ? SwitchWidth - knob - 3f : 3f, 3f, knob, knob);
                Color on = enabled ? UiTheme.Accent : UiTheme.TextFaint;
                switchTrack.SelfModulate = cell.On ? UiTheme.Fade(on, 0.55f) : UiTheme.Fade(UiTheme.Text, 0.12f);
                switchKnob.SelfModulate = cell.On ? UiTheme.Text : UiTheme.TextDim;
                UiKit.SetAlignment(label, TextAlign.Left);
                UiBox.Set(label, x + SwitchWidth + 10f, 0f, Mathf.Max(1f, textWidth + 4f), size.Y);
            }
        }
    }
}
