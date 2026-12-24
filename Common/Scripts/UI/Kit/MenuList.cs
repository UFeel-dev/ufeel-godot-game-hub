using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    public sealed class MenuList : IMenuList, IMenuListView
    {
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
        private readonly MenuListState state;

        public MenuList(UiKit kit, Control area, int visibleRows, float rowHeight, float labelSize)
        {
            this.area = area;
            for (int i = 0; i < visibleRows; i++)
                rows.Add(new Row(kit, area, i, rowHeight, labelSize));
            state = new MenuListState(this, visibleRows);
        }

        public int Selected => state.Selected;

        public bool UseVerticalKeys { get => state.UseVerticalKeys; set => state.UseVerticalKeys = value; }

        public bool UseGaze { get => state.UseGaze; set => state.UseGaze = value; }

        public bool AllowBack { get => state.AllowBack; set => state.AllowBack = value; }

        public bool PlaysSounds { get => state.PlaysSounds; set => state.PlaysSounds = value; }

        public UiSkin? Skin { get; set; }

        private UiSkin ActiveSkin => Skin ?? UiSkin.Current;

        public void SetItems(IReadOnlyList<MenuEntry> source, int selection) => state.SetItems(source, selection);

        public void SetItem(int index, MenuEntry item) => state.SetItem(index, item);

        public MenuAction HandleInput(float deltaTime, IPointer mouse) => state.HandleInput(deltaTime, mouse);

        public MenuAction HandlePointerInput(float deltaTime, IPointer mouse) => state.HandlePointerInput(deltaTime, mouse);

        public MenuAction HandleGazeInput() => state.HandleGazeInput();

        public void Select(int index) => state.Select(index);

        public MenuAction Step(int step) => state.Step(step);

        public void Tick(float deltaTime)
        {
            float blend = 1f - Mathf.Exp(-AnimationSpeed * deltaTime);
            for (int i = 0; i < rows.Count; i++)
                rows[i].Animate(state.First + i == Selected, blend, ActiveSkin);
        }

        bool IMenuListView.IsUnder(IPointer mouse) => ((PointerInput)mouse).IsOver(area);

        float IMenuListView.DistanceTo(int row, IPointer mouse) => ((PointerInput)mouse).DistanceTo(rows[row].Rect);

        (bool Above, bool Below) IMenuListView.PointsBeyond(IPointer mouse)
        {
            Vector2 size = area.Size;
            float rowHeight = size.Y / rows.Count;
            Vector2 local = ((PointerInput)mouse).LocalIn(area);
            if (!area.IsVisibleInTree() || local.X < 0f || local.X > size.X)
                return default;

            return (local.Y < 0f && local.Y > -rowHeight, local.Y > size.Y && local.Y < size.Y + rowHeight);
        }

        void IMenuListView.Refresh(bool snap)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].Bind(state.EntryAt(i));
                if (snap)
                    rows[i].Animate(state.First + i == Selected, 1f, ActiveSkin);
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
                bar = UiKit.NewImage("Cursor", Rect, kit.Sprites[marker == UiIcon.None ? UiIcon.Play : marker], UiTheme.Accent);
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
                    bar.Texture = sprites[marker == UiIcon.None ? UiIcon.Play : marker];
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
