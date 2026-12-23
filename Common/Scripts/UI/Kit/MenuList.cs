using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    public sealed class MenuList : IMenuList
    {
        private const float RepeatDelay = 0.35f;
        private const float RepeatInterval = 0.07f;
        private const float AnimationSpeed = 18f;
        private const float CursorSize = 22f;
        private const float TextInset = 22f;
        private const float SelectedShift = 6f;
        private const float LineHeight = 1.25f;
        private const float IconSize = 26f;
        private const float IconGap = 12f;
        private const float RightColumn = 140f;
        private static readonly Vector2 PlateSize = new(36f, 50f);

        private readonly Control area;
        private readonly List<Row> rows = new();
        private readonly List<MenuEntry> items = new();

        private readonly HandListScroll handScroll = new();
        private readonly PointerPick pick = new(60f);

        private int windowStart;
        private int repeatDirection;
        private float repeatTimer;

        public MenuList(UiKit kit, Control area, int visibleRows, float rowHeight, float labelSize)
        {
            this.area = area;
            for (int i = 0; i < visibleRows; i++)
                rows.Add(new Row(kit, area, i, rowHeight, labelSize));
        }

        public int Selected { get; private set; }

        public bool UseVerticalKeys { get; set; } = true;

        public bool UseGaze { get; set; } = true;

        public bool AllowBack { get; set; } = true;

        public bool PlaysSounds { get; set; } = true;

        public UiSkin? Skin { get; set; }

        private UiSkin ActiveSkin => Skin ?? UiSkin.Current;

        public void SetItems(IReadOnlyList<MenuEntry> source, int selection)
        {
            items.Clear();
            for (int i = 0; i < source.Count; i++)
                items.Add(source[i]);
            Selected = items.Count == 0 ? 0 : Mathf.Clamp(selection, 0, items.Count - 1);
            windowStart = 0;
            Refresh(true);
        }

        public void SetItem(int index, MenuEntry item)
        {
            items[index] = item;
            Refresh(false);
        }

        MenuAction IMenuList.HandleInput(float deltaTime, IPointer mouse) => HandleInput(deltaTime, (PointerInput)mouse);

        public MenuAction HandleInput(float deltaTime, PointerInput mouse)
        {
            MenuAction action = ReadInput(deltaTime, mouse);
            Feedback(action);
            return action;
        }

        public MenuAction HandlePointerInput(float deltaTime, PointerInput mouse)
        {
            MenuAction action = AllowBack && MenuKeys.GestureBack() ? MenuAction.Back : HandlePointer(deltaTime, mouse);
            Feedback(action);
            return action;
        }

        public MenuAction HandleGazeInput()
        {
            EyeControl.Listen();
            MenuAction action = AllowBack && MenuKeys.GestureBack() ? MenuAction.Back : ReadGaze();
            Feedback(action);
            return action;
        }

        public void Select(int index)
        {
            if (items.Count == 0)
                return;

            Selected = Mathf.Clamp(index, 0, items.Count - 1);
            Refresh(false);
        }

        public MenuAction Step(int step)
        {
            MenuAction action = Move(step);
            Feedback(action);
            return action;
        }

        public void Tick(float deltaTime)
        {
            float blend = 1f - Mathf.Exp(-AnimationSpeed * deltaTime);
            for (int i = 0; i < rows.Count; i++)
                rows[i].Animate(windowStart + i == Selected, blend, ActiveSkin);
        }

        private MenuAction ReadInput(float deltaTime, PointerInput mouse)
        {
            if (UseGaze)
                EyeControl.Listen();
            if (AllowBack && MenuKeys.Back())
                return MenuAction.Back;
            if (MenuKeys.Confirm() || FrameInput.KeyDown(Key.Space))
                return items.Count > 0 ? MenuAction.Confirmed : MenuAction.None;

            MenuAction gazeAction = ReadGaze();
            if (gazeAction != MenuAction.None)
                return gazeAction;

            MenuAction pointerAction = HandlePointer(deltaTime, mouse);
            if (pointerAction != MenuAction.None)
                return pointerAction;

            int direction = Direction();
            if (direction == 0)
            {
                repeatDirection = 0;
                return MenuAction.None;
            }

            if (direction != repeatDirection)
            {
                repeatDirection = direction;
                repeatTimer = RepeatDelay;
                return Apply(direction);
            }

            repeatTimer -= deltaTime;
            if (repeatTimer > 0f)
                return MenuAction.None;

            repeatTimer = RepeatInterval;
            return Apply(direction);
        }

        private MenuAction ReadGaze()
        {
            return EyeControl.Take() switch
            {
                GazeAction.Previous => Move(-1),
                GazeAction.Next => Move(1),
                GazeAction.Open when items.Count > 0 => MenuAction.Confirmed,
                _ => MenuAction.None,
            };
        }

        private MenuAction Move(int step)
        {
            if (items.Count < 2)
                return MenuAction.None;

            Selected = (Selected + step + items.Count) % items.Count;
            Refresh(false);
            return MenuAction.Moved;
        }

        private void Feedback(MenuAction action)
        {
            if (!PlaysSounds)
                return;

            switch (action)
            {
                case MenuAction.Moved:
                case MenuAction.Decrease:
                case MenuAction.Increase:
                    GameSounds.Play(SoundCue.MenuMove);
                    break;
                case MenuAction.Confirmed:
                    GameSounds.Play(SoundCue.MenuConfirm);
                    break;
                case MenuAction.Back:
                    GameSounds.Play(SoundCue.MenuBack);
                    break;
            }
        }

        private int Direction()
        {
            if (UseVerticalKeys && MenuKeys.Up(true))
                return 1;
            if (UseVerticalKeys && MenuKeys.Down(true))
                return 2;
            if (MenuKeys.Left(true))
                return 3;
            return MenuKeys.Right(true) ? 4 : 0;
        }

        private MenuAction Apply(int direction)
        {
            return direction switch
            {
                1 => Move(-1),
                2 => Move(1),
                3 => MenuAction.Decrease,
                _ => MenuAction.Increase,
            };
        }

        private MenuAction HandlePointer(float deltaTime, PointerInput mouse)
        {
            (bool above, bool below) = PointsBeyond(mouse);
            int scroll = handScroll.Tick(deltaTime, above && windowStart > 0, below && windowStart + rows.Count < items.Count);
            if (scroll != 0)
            {
                Selected = scroll < 0 ? windowStart - 1 : windowStart + rows.Count;
                Refresh(false);
                return MenuAction.Moved;
            }

            if (mouse.Scroll != 0f && mouse.IsOver(area))
                return Move(mouse.Scroll > 0f ? -1 : 1);

            pick.Clear();
            for (int i = 0; i < rows.Count && windowStart + i < items.Count; i++)
                pick.Offer(windowStart + i, mouse.DistanceTo(rows[i].Rect));
            if (pick.Index < 0)
                return MenuAction.None;

            if (mouse.Pressed)
            {
                Selected = pick.Index;
                return MenuAction.Confirmed;
            }

            if (!mouse.Moved || Selected == pick.Index)
                return MenuAction.None;

            Selected = pick.Index;
            return MenuAction.Moved;
        }

        private (bool Above, bool Below) PointsBeyond(PointerInput mouse)
        {
            Vector2 size = area.Size;
            float rowHeight = size.Y / rows.Count;
            Vector2 local = mouse.LocalIn(area);
            if (!area.IsVisibleInTree() || local.X < 0f || local.X > size.X)
                return default;

            return (local.Y < 0f && local.Y > -rowHeight, local.Y > size.Y && local.Y < size.Y + rowHeight);
        }

        private void Refresh(bool snap)
        {
            if (Selected < windowStart)
                windowStart = Selected;
            else if (Selected >= windowStart + rows.Count)
                windowStart = Selected - rows.Count + 1;

            for (int i = 0; i < rows.Count; i++)
            {
                int index = windowStart + i;
                rows[i].Bind(index < items.Count ? items[index] : null);
                if (snap)
                    rows[i].Animate(index == Selected, 1f, ActiveSkin);
            }
        }

        private sealed class Row
        {
            private readonly Control content;
            private readonly TextureRect highlight;
            private readonly TextureRect bar;
            private readonly Label label;
            private readonly Label caption;
            private readonly RichTextLabel detail;
            private readonly TextureRect icon;
            private readonly TextureRect plate;
            private readonly Label plateNumber;
            private readonly SpriteLibrary sprites;
            private readonly float height;
            private readonly float labelSize;

            private float selection;
            private bool isEnabled = true;
            private Color plateColor;
            private UiIcon marker;

            public Row(UiKit kit, Control parent, int index, float height, float labelSize)
            {
                this.height = height;
                this.labelSize = labelSize;
                sprites = kit.Sprites;
                Rect = UiKit.NewRect("Row", parent);
                UiLayout.Row(Rect, index * height, height);

                highlight = kit.NewSolid("Highlight", Rect, UiTheme.Clear);
                UiLayout.Stretch(highlight);
                marker = UiSkin.Current.MarkerIcon;
                bar = UiKit.NewImage("Cursor", Rect, kit.Sprites.Icon(marker) ?? kit.Sprites.Play, UiTheme.Accent);
                UiLayout.Place(bar, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.Zero, new Vector2(CursorSize, CursorSize));
                bar.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;

                content = UiKit.NewRect("Content", Rect);
                UiLayout.Stretch(content);
                UiLayout.SetOffsets(content, new Vector2(TextInset, 0f), new Vector2(-TextInset, 0f));

                label = kit.NewText("Label", content, labelSize, true, TextAlign.Left, UiTheme.Text);
                label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                caption = kit.NewText("Caption", content, UiTheme.Small, false, TextAlign.TopLeft, UiTheme.TextFaint);
                caption.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                detail = kit.NewRichText("Detail", content, UiTheme.Body, true, TextAlign.Right, UiTheme.TextDim);
                UiLayout.Stretch(detail);
                icon = UiKit.NewImage("Icon", content, kit.Sprites.Solid, UiTheme.TextDim);
                UiLayout.Place(icon, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.Zero, new Vector2(IconSize, IconSize));
                icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
                plate = UiKit.NewImage("Plate", content, kit.Sprites.Solid, Colors.White);
                UiLayout.Place(plate, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.Zero, PlateSize);
                plateNumber = kit.NewText("Number", plate, UiTheme.Body, true, TextAlign.Center, UiTheme.Backdrop);
                UiLayout.Stretch(plateNumber);
            }

            public Control Rect { get; }

            public void Bind(MenuEntry? item)
            {
                Rect.Visible = item.HasValue;
                if (!item.HasValue)
                    return;

                bool hasCaption = !string.IsNullOrEmpty(item.Value.Caption);
                isEnabled = item.Value.IsEnabled;
                label.Text = item.Value.Label;
                caption.Text = item.Value.Caption;
                bool hasPlate = item.Value.Plate.HasValue;
                detail.Text = hasPlate ? string.Empty : item.Value.Detail;
                plate.Visible = hasPlate;
                if (hasPlate)
                {
                    plateColor = item.Value.Plate!.Value.ToColor();
                    plate.SelfModulate = plateColor;
                    plateNumber.Text = item.Value.Detail;
                    plateNumber.SelfModulate = plateColor.Luminance * plateColor.A < 0.35f ? UiTheme.Text : UiTheme.Backdrop;
                }

                icon.Visible = item.Value.Icon != null;
                if (item.Value.Icon != null)
                    icon.Texture = (Texture2D)item.Value.Icon;
                UiLayout.Stretch(detail);
                detail.OffsetRight = item.Value.Icon != null ? -(IconSize + IconGap) : 0f;
                UiKit.SetAlignment(label, hasCaption ? TextAlign.BottomLeft : TextAlign.Left);
                UiLayout.Stretch(label);
                UiLayout.Stretch(caption);
                if (hasCaption)
                {
                    UiLayout.SetOffsetMin(label, new Vector2(0f, Mathf.Min(height * 0.48f, height - (labelSize * LineHeight))));
                    UiLayout.SetOffsetMax(caption, new Vector2(0f, -height * 0.56f));
                }
                bool hasRight = !string.IsNullOrEmpty(item.Value.Detail) || item.Value.Icon != null || hasPlate;
                label.OffsetRight = hasRight ? -RightColumn : 0f;
            }

            public void Animate(bool isSelected, float blend, UiSkin skin)
            {
                selection = Mathf.Lerp(selection, isSelected ? 1f : 0f, blend);
                if (skin.MarkerIcon != marker)
                {
                    marker = skin.MarkerIcon;
                    bar.Texture = sprites.Icon(marker) ?? sprites.Play;
                }

                Color accent = isEnabled ? skin.Accent.ToColor() : UiTheme.TextFaint;
                highlight.SelfModulate = UiTheme.Fade(accent, (skin.Panel == UiPanelShape.Chamfered ? 0.2f : 0.05f) * selection);
                bar.SelfModulate = UiTheme.Fade(accent, selection);
                label.SelfModulate = isEnabled ? UiTheme.TextDim.Lerp(UiTheme.Text, selection) : UiTheme.TextFaint.Lerp(UiTheme.TextDim, selection * 0.5f);
                caption.SelfModulate = UiTheme.TextFaint.Lerp(UiTheme.TextDim, selection);
                icon.SelfModulate = isEnabled ? UiTheme.TextDim : UiTheme.TextFaint;
                UiLayout.SetPosition(content, new Vector2(SelectedShift * selection, 0f));
            }
        }
    }
}
