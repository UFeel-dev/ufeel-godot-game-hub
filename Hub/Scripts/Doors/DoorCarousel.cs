using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public sealed class DoorCarousel
    {
        private const float CardWidth = 820f;
        private const float CardHeight = 280f;
        private const float CardRadius = 8f;
        private const float CardOpacity = 0.88f;
        private const float HintGap = 48f;
        private const float SideWidth = 0.25f;
        private const float TitleTop = 96f;
        private const float TitleHeight = 90f;
        private const float PlateGap = 24f;
        private static readonly Vector2 PlateSize = new(48f, 66f);
        private const string Instructions = "Glance aside and back to change room, blink twice to open it, close your eyes for 1.5 s to go back";

        private readonly Control root;
        private readonly Label heading;
        private readonly Label title;
        private readonly Label caption;
        private readonly TextureRect plate;
        private readonly Label plateNumber;
        private readonly Side previous;
        private readonly Side next;

        public DoorCarousel(UiKit kit, Control canvas)
        {
            root = UiKit.NewRect("Carousel", canvas);
            UiLayout.Stretch(root);
            previous = new Side(kit, root, 0f, 90f);
            next = new Side(kit, root, 1f - SideWidth, -90f);

            Vector2 center = new(0.5f, 0.5f);
            Panel card = kit.NewRounded("Card", root, UiTheme.Fade(UiTheme.Backdrop, CardOpacity), CardRadius);
            UiLayout.Place(card, center, Vector2.Zero, new Vector2(CardWidth, CardHeight));
            heading = kit.NewText("Heading", card, UiTheme.Heading, false, TextAlign.Center, UiTheme.TextDim);
            UiLayout.Row(heading, 36f, 44f);
            title = kit.NewText("Title", card, UiTheme.Display, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Row(title, TitleTop, TitleHeight);
            plate = kit.NewSolid("Plate", card, Colors.White);
            plateNumber = kit.NewText("Number", plate, UiTheme.Heading, true, TextAlign.Center, UiTheme.Backdrop);
            UiLayout.Stretch(plateNumber);
            caption = kit.NewText("Caption", card, UiTheme.Body, false, TextAlign.Center, UiTheme.TextDim);
            UiLayout.Row(caption, 204f, 40f);

            Label hint = kit.NewText("Hint", root, UiTheme.Small, false, TextAlign.Center, UiTheme.TextDim);
            UiLayout.Place(hint, center, new Vector2(0f, -(CardHeight / 2f) - HintGap), new Vector2(CardWidth, 32f));
            hint.Text = Instructions;
            root.Visible = false;
        }

        public void SetVisible(bool visible)
        {
            root.Visible = visible;
        }

        public void Set(string menuTitle, IReadOnlyList<MenuEntry> entries, int selected, int direction)
        {
            int count = entries.Count;
            MenuEntry entry = count > 0 ? entries[Mathf.Clamp(selected, 0, count - 1)] : new MenuEntry(string.Empty);
            heading.Text = menuTitle;
            title.Text = entry.Label;
            caption.Text = entry.Caption;
            ShowPlate(entry);
            previous.Set(count > 1 ? entries[(selected - 1 + count) % count].Label : null, direction < 0);
            next.Set(count > 1 ? entries[(selected + 1) % count].Label : null, direction > 0);
        }

        private void ShowPlate(MenuEntry entry)
        {
            plate.Visible = entry.Plate.HasValue;
            float shift = 0f;
            if (entry.Plate.HasValue)
            {
                Color color = entry.Plate.Value.ToColor();
                plate.SelfModulate = color;
                plateNumber.Text = entry.Detail;
                plateNumber.SelfModulate = color.Luminance * color.A < 0.35f ? UiTheme.Text : UiTheme.Backdrop;
                float textWidth = UiKit.Measure(title, entry.Label).X;
                shift = (PlateSize.X + PlateGap) / 2f;
                float plateX = -(PlateGap + textWidth) / 2f;
                UiLayout.Place(plate, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(plateX, -TitleTop - (TitleHeight / 2f)), PlateSize);
            }

            UiLayout.SetOffsetMin(title, new Vector2(shift * 2f, UiLayout.GetOffsetMin(title).Y));
        }

        private sealed class Side
        {
            private const float IdleOpacity = 0.04f;
            private const float ActiveOpacity = 0.2f;
            private const float ArrowSize = 48f;
            private const float LabelWidth = 380f;

            private static readonly Color Accent = UiSkin.Hub.Accent.ToColor();

            private readonly TextureRect zone;
            private readonly TextureRect arrow;
            private readonly Label label;

            public Side(UiKit kit, Control parent, float left, float angle)
            {
                zone = kit.NewSolid("Side", parent, UiTheme.Fade(Accent, IdleOpacity));
                UiLayout.SetAnchors(zone, new Vector2(left, 0f), new Vector2(left + SideWidth, 1f));
                UiLayout.SetOffsets(zone, Vector2.Zero, Vector2.Zero);

                Vector2 center = new(0.5f, 0.5f);
                arrow = UiKit.NewImage("Arrow", zone, kit.Sprites[UiIcon.Triangle], UiTheme.TextDim);
                UiLayout.Place(arrow, center, new Vector2(0f, 48f), Vector2.One * ArrowSize);
                UiLayout.SetRotation(arrow, angle);
                label = kit.NewText("Label", zone, UiTheme.Heading, false, TextAlign.Top, UiTheme.TextDim);
                UiLayout.Place(label, center, new Vector2(0f, -40f), new Vector2(LabelWidth, 90f));
            }

            public void Set(string? name, bool active)
            {
                zone.Visible = name != null;
                label.Text = name ?? string.Empty;
                zone.SelfModulate = UiTheme.Fade(Accent, active ? ActiveOpacity : IdleOpacity);
                arrow.SelfModulate = active ? Accent : UiTheme.TextDim;
            }
        }
    }
}
