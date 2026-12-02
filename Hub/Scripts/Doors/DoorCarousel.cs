using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public sealed class DoorCarousel
    {
        private const float CardWidth = 820f;
        private const float CardHeight = 300f;
        private const float CardRadius = 24f;
        private const float CardOpacity = 0.88f;
        private const float HintGap = 48f;
        private const string Instructions = "Look at a side to change room, at the middle to open it";

        private readonly Control root;
        private readonly Label heading;
        private readonly Label title;
        private readonly Label caption;
        private readonly Side previous;
        private readonly Side next;

        public DoorCarousel(UiKit kit, Control canvas)
        {
            root = UiKit.NewRect("Carousel", canvas);
            UiLayout.Stretch(root);
            previous = new Side(kit, root, 0f, 90f);
            next = new Side(kit, root, 1f - (GazeMenuInput.SideZone / 2f), -90f);

            Vector2 center = new(0.5f, 0.5f);
            Panel card = kit.NewRounded("Card", root, UiTheme.Fade(UiTheme.Backdrop, CardOpacity), CardRadius);
            UiLayout.Place(card, center, Vector2.Zero, new Vector2(CardWidth, CardHeight));
            heading = kit.NewText("Heading", card, UiTheme.Heading, false, TextAlign.Center, UiTheme.TextDim);
            UiLayout.Row(heading, 36f, 44f);
            title = kit.NewText("Title", card, UiTheme.Display, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Row(title, 96f, 90f);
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

        public void Set(string menuTitle, IReadOnlyList<MenuEntry> entries, int selected, int direction, float stepProgress)
        {
            int count = entries.Count;
            MenuEntry entry = count > 0 ? entries[Mathf.Clamp(selected, 0, count - 1)] : new MenuEntry(string.Empty);
            heading.Text = menuTitle;
            title.Text = entry.Label;
            caption.Text = string.IsNullOrEmpty(entry.Detail) ? entry.Caption : DoorCaption(entry);
            previous.Set(count > 1 ? entries[(selected - 1 + count) % count].Label : null, direction < 0 ? stepProgress : 0f);
            next.Set(count > 1 ? entries[(selected + 1) % count].Label : null, direction > 0 ? stepProgress : 0f);
        }

        private static string DoorCaption(MenuEntry entry)
        {
            return string.IsNullOrEmpty(entry.Caption) ? $"Door {entry.Detail}" : $"Door {entry.Detail} · {entry.Caption}";
        }

        private sealed class Side
        {
            private const float IdleOpacity = 0.04f;
            private const float ActiveOpacity = 0.2f;
            private const float ArrowSize = 48f;
            private const float LabelWidth = 380f;

            private readonly TextureRect zone;
            private readonly TextureRect arrow;
            private readonly Label label;

            public Side(UiKit kit, Control parent, float left, float angle)
            {
                zone = kit.NewSolid("Side", parent, UiTheme.Fade(UiTheme.Accent, IdleOpacity));
                UiLayout.SetAnchors(zone, new Vector2(left, 0f), new Vector2(left + (GazeMenuInput.SideZone / 2f), 1f));
                UiLayout.SetOffsets(zone, Vector2.Zero, Vector2.Zero);

                Vector2 center = new(0.5f, 0.5f);
                arrow = UiKit.NewImage("Arrow", zone, kit.Sprites.Triangle, UiTheme.TextDim);
                UiLayout.Place(arrow, center, new Vector2(0f, 48f), Vector2.One * ArrowSize);
                UiLayout.SetRotation(arrow, angle);
                label = kit.NewText("Label", zone, UiTheme.Heading, false, TextAlign.Top, UiTheme.TextDim);
                UiLayout.Place(label, center, new Vector2(0f, -40f), new Vector2(LabelWidth, 90f));
            }

            public void Set(string? name, float progress)
            {
                zone.Visible = name != null;
                label.Text = name ?? string.Empty;
                zone.SelfModulate = UiTheme.Fade(UiTheme.Accent, Mathf.Lerp(IdleOpacity, ActiveOpacity, progress));
                arrow.SelfModulate = UiTheme.TextDim.Lerp(UiTheme.Accent, progress);
            }
        }
    }
}
