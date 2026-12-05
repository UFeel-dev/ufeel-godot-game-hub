using System;
using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    public sealed class UiChipGrid
    {
        private const float TitleHeight = 30f;
        private const float Gap = 8f;
        private const float SectionGap = 10f;
        private const float ScrollStep = 60f;
        private const float RepeatDelay = 0.35f;
        private const float RepeatInterval = 0.08f;

        private readonly Control root;
        private readonly Control content;
        private readonly List<UiButton> chips = new();
        private readonly List<(int Row, int Column)> cells = new();
        private readonly List<float> rowTops = new();
        private readonly float chipHeight;
        private readonly float contentHeight;

        private float scroll;
        private int repeatDirection;
        private float repeatTimer;
        private PointerInput? pointer;

        public UiChipGrid(UiKit kit, Control parent, Rect2 area, IReadOnlyList<ChipSection> sections, int columns, float chipHeight = 38f)
        {
            ArgumentNullException.ThrowIfNull(kit);
            ArgumentNullException.ThrowIfNull(sections);
            this.chipHeight = chipHeight;
            root = UiKit.NewRect("ChipGrid", parent);
            UiBox.Set(root, area);
            root.ClipContents = true;
            content = UiKit.NewRect("Content", root);
            UiBox.Set(content, 0f, 0f, area.Size.X, area.Size.Y);

            float chipWidth = (area.Size.X - ((columns - 1) * Gap)) / columns;
            float y = 0f;
            int row = 0;
            foreach (ChipSection section in sections)
            {
                Label title = kit.NewText("Section", content, UiTheme.Tiny, true, TextAlign.Left, UiTheme.TextFaint);
                UiBox.Set(title, 4f, y, area.Size.X, TitleHeight);
                title.Text = section.Title.ToUpperInvariant();
                y += TitleHeight;
                for (int i = 0; i < section.Items.Count; i++)
                {
                    int column = i % columns;
                    if (column == 0 && i > 0)
                    {
                        y += chipHeight + Gap;
                        row++;
                    }

                    if (column == 0)
                        rowTops.Add(y);

                    UiButton chip = new(kit, content, section.Items[i]);
                    UiBox.Set(chip.Root, column * (chipWidth + Gap), y, chipWidth, chipHeight);
                    chips.Add(chip);
                    cells.Add((row, column));
                }

                y += chipHeight + SectionGap;
                row++;
            }

            contentHeight = y;
            Paint();
        }

        public int Selected { get; private set; }

        public bool HasFocus { get; set; }

        public int? Marked { get; set; }

        public int Count => chips.Count;

        public TableEvent HandleInput(float deltaTime, PointerInput mouse)
        {
            ArgumentNullException.ThrowIfNull(mouse);
            pointer = mouse;
            if (chips.Count == 0)
                return default;

            if (mouse.Scroll != 0f && mouse.IsOver(root))
            {
                ScrollBy(mouse.Scroll > 0f ? -ScrollStep : ScrollStep);
                return default;
            }

            for (int i = 0; i < chips.Count; i++)
            {
                if (!mouse.IsOver(chips[i].Root) || !mouse.IsOver(root))
                    continue;

                if (mouse.Pressed)
                {
                    HasFocus = true;
                    Selected = i;
                    Paint();
                    return new TableEvent(TableAction.Confirmed, i, fromPointer: true);
                }

                if (mouse.Moved && (Selected != i || !HasFocus))
                {
                    HasFocus = true;
                    Selected = i;
                    Paint();
                    return new TableEvent(TableAction.Moved, i, fromPointer: true);
                }
            }

            if (!HasFocus)
                return default;

            if (MenuKeys.Confirm() || FrameInput.KeyDown(Key.Space))
                return new TableEvent(TableAction.Confirmed, Selected);

            int direction = Direction();
            if (direction == 0)
            {
                repeatDirection = 0;
                return default;
            }

            if (direction == repeatDirection)
            {
                repeatTimer -= deltaTime;
                if (repeatTimer > 0f)
                    return default;

                repeatTimer = RepeatInterval;
            }
            else
            {
                repeatDirection = direction;
                repeatTimer = RepeatDelay;
            }

            return Move(direction);
        }

        public void Tick(float deltaTime)
        {
            foreach (UiButton chip in chips)
                chip.Tick(deltaTime, pointer);
        }

        public void Paint()
        {
            for (int i = 0; i < chips.Count; i++)
                chips[i].Active = i == Marked || (HasFocus && i == Selected);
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

        private TableEvent Move(int direction)
        {
            (int row, int column) = cells[Selected];
            int next = Selected;
            switch (direction)
            {
                case 3:
                    next = Math.Max(0, Selected - 1);
                    break;
                case 4:
                    next = Math.Min(chips.Count - 1, Selected + 1);
                    break;
                default:
                    int targetRow = row + (direction == 1 ? -1 : 1);
                    if (direction == 1 && row == cells[0].Row)
                        return new TableEvent(TableAction.ExitUp, Selected);

                    next = Closest(targetRow, column, direction == 1 ? -1 : 1);
                    break;
            }

            if (next == Selected)
                return default;

            Selected = next;
            Paint();
            Reveal();
            GameSounds.Play(SoundCue.MenuMove);
            return new TableEvent(TableAction.Moved, Selected);
        }

        private int Closest(int targetRow, int column, int step)
        {
            int best = Selected;
            for (int candidateRow = targetRow; candidateRow >= cells[0].Row && candidateRow <= cells[^1].Row; candidateRow += step)
            {
                int bestDistance = int.MaxValue;
                for (int i = 0; i < cells.Count; i++)
                {
                    if (cells[i].Row != candidateRow)
                        continue;

                    int distance = Math.Abs(cells[i].Column - column);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = i;
                    }
                }

                if (bestDistance != int.MaxValue)
                    return best;
            }

            return best;
        }

        private void Reveal()
        {
            float top = chips[Selected].Root.OffsetTop;
            float height = root.Size.Y;
            if (top - TitleHeight < scroll)
                ScrollBy(top - TitleHeight - scroll);
            else if (top + chipHeight > scroll + height)
                ScrollBy(top + chipHeight - scroll - height);
        }

        private void ScrollBy(float amount)
        {
            scroll = Mathf.Clamp(scroll + amount, 0f, Mathf.Max(0f, contentHeight - root.Size.Y));
            content.OffsetTop = -scroll;
            content.OffsetBottom = root.Size.Y - scroll;
        }
    }
}
