using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    public sealed class KeyBar : IKeyBar
    {
        private const float CapHeight = 32f;
        private const float CapPadding = 10f;
        private const float CapGap = 5f;
        private const float LabelGap = 10f;
        private const float ItemGap = 34f;
        private const float ArrowSize = 12f;
        private const float BottomOffset = 36f;

        private readonly UiKit kit;
        private readonly Control root;
        private readonly List<Control> items = new();
        private readonly List<int> actions = new();

        public KeyBar(UiKit kit, Node parent)
        {
            this.kit = kit;
            root = UiKit.NewRect("KeyBar", parent);
            UiLayout.Place(root, Vector2.Zero, Vector2.Zero, new Vector2(UiTheme.Margin, BottomOffset), new Vector2(1600f, CapHeight));
        }

        public void SetVisible(bool visible)
        {
            root.Visible = visible;
        }

        public void Set(IReadOnlyList<KeyHint> hints)
        {
            root.Visible = true;
            foreach (Control item in items)
            {
                root.RemoveChild(item);
                item.QueueFree();
            }
            items.Clear();
            actions.Clear();

            float x = 0f;
            foreach (KeyHint hint in hints)
            {
                Control item = UiKit.NewRect("Hint", root);
                float width = BuildItem(item, hint);
                UiLayout.Place(item, Vector2.Zero, Vector2.Zero, new Vector2(x, 0f), new Vector2(width, CapHeight));
                items.Add(item);
                actions.Add(hint.Action);
                x += width + ItemGap;
            }
        }

        void IKeyBar.SetHints(IReadOnlyList<KeyHint> hints) => Set(hints);

        int IKeyBar.Clicked(IPointer mouse) => Clicked((PointerInput)mouse);

        public int Clicked(PointerInput mouse)
        {
            if (!mouse.Pressed || !root.IsVisibleInTree())
                return -1;

            for (int i = 0; i < items.Count; i++)
            {
                if (mouse.IsOver(items[i]))
                    return actions[i];
            }
            return -1;
        }

        private static float ArrowAngle(string key)
        {
            return key switch
            {
                KeyHint.Down => 180f,
                KeyHint.Left => 90f,
                KeyHint.Right => -90f,
                _ => 0f,
            };
        }

        private static bool IsArrow(string key)
        {
            return key is KeyHint.Up or KeyHint.Down or KeyHint.Left or KeyHint.Right;
        }

        private float BuildItem(Control item, KeyHint hint)
        {
            float x = 0f;
            foreach (string key in hint.Keys)
            {
                x += BuildCap(item, key, x) + CapGap;
            }

            RichTextLabel label = kit.NewRichText("Label", item, UiTheme.Small, false, TextAlign.Left, UiTheme.TextDim);
            label.Text = hint.Label;
            float labelWidth = label.GetContentWidth();
            float labelX = x - CapGap + LabelGap;
            UiLayout.Place(label, Vector2.Zero, Vector2.Zero, new Vector2(labelX, 0f), new Vector2(labelWidth + 4f, CapHeight));
            return labelX + labelWidth;
        }

        private float BuildCap(Control item, string key, float x)
        {
            Panel cap = kit.NewRounded("Key", item, UiTheme.Fade(UiTheme.Text, 0.12f), 6f);
            float width = CapHeight;
            if (IsArrow(key))
            {
                TextureRect arrow = UiKit.NewImage("Arrow", cap, kit.Sprites.Triangle, UiTheme.Text);
                UiLayout.Place(arrow, new Vector2(0.5f, 0.5f), Vector2.Zero, new Vector2(ArrowSize, ArrowSize));
                UiLayout.SetRotation(arrow, ArrowAngle(key));
            }
            else
            {
                Label text = kit.NewText("Text", cap, UiTheme.Tiny, true, TextAlign.Center, UiTheme.Text);
                text.Text = key;
                width = Mathf.Max(CapHeight, UiKit.Measure(text, key).X + (2f * CapPadding));
                UiLayout.Stretch(text);
            }

            UiLayout.Place(cap, Vector2.Zero, Vector2.Zero, new Vector2(x, 0f), new Vector2(width, CapHeight));
            return width;
        }
    }
}
