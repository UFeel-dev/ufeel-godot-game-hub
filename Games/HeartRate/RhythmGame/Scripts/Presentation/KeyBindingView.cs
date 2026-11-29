using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class KeyBindingView
    {
        private const float ColumnWidth = 150f;
        private const float CapWidth = 120f;
        private const float CapHeight = 64f;
        private const float DotSize = 40f;
        private const float BlinkSpeed = 6f;

        private readonly Control root;
        private readonly Panel[] caps = new Panel[LaneMask.LaneCount * KeyBindings.SlotCount];
        private readonly Label[] labels = new Label[LaneMask.LaneCount * KeyBindings.SlotCount];

        private int selected;
        private bool listening;
        private float time;

        public KeyBindingView(UiKit kit, Node parent)
        {
            root = UiKit.NewRect("Keys", parent);
            UiLayout.Stretch(root);

            Control column = UiKit.NewRect("Content", root);
            UiLayout.Place(column, new Vector2(0.5f, 0.5f), Vector2.Zero, new Vector2(ColumnWidth * LaneMask.LaneCount, 360f));
            Label title = kit.NewText("Title", column, UiTheme.Title, true, TextAlign.BottomLeft, UiTheme.Text);
            UiLayout.Row(title, 0f, 60f);
            title.Text = "Keys";

            for (int lane = 0; lane < LaneMask.LaneCount; lane++)
            {
                float x = (lane + 0.5f) * ColumnWidth;
                TextureRect dot = UiKit.NewImage("Lane", column, kit.Sprites.Ring, UiTheme.Fade(RhythmTheme.Lane(lane), 0.8f));
                UiLayout.Place(dot, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(x, -120f), Vector2.One * DotSize);
                for (int slot = 0; slot < KeyBindings.SlotCount; slot++)
                {
                    int index = Index(lane, slot);
                    caps[index] = kit.NewRounded("Key", column, UiTheme.Clear, 8f);
                    UiLayout.Place(caps[index], new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(x, -200f - (slot * (CapHeight + 14f))), new Vector2(CapWidth, CapHeight));
                    labels[index] = kit.NewText("Label", caps[index], UiTheme.Body, true, TextAlign.Center, UiTheme.Text);
                    UiLayout.Stretch(labels[index]);
                }
            }

            root.Visible = false;
        }

        public static int Index(int lane, int slot)
        {
            return (slot * LaneMask.LaneCount) + lane;
        }

        public void SetVisible(bool visible)
        {
            root.Visible = visible;
        }

        public Control Cap(int index)
        {
            return caps[index];
        }

        public void SetLabel(int index, string label)
        {
            labels[index].Text = label;
        }

        public void SetSelection(int index, bool isListening)
        {
            selected = index;
            listening = isListening;
        }

        public void Tick(float deltaTime)
        {
            time += deltaTime;
            for (int i = 0; i < caps.Length; i++)
            {
                bool isSelected = i == selected;
                float blink = isSelected && listening ? 0.5f + (0.5f * Mathf.Sin(time * BlinkSpeed)) : 1f;
                caps[i].SelfModulate = isSelected ? UiTheme.Fade(UiTheme.Accent, 0.22f * blink) : UiTheme.Fade(UiTheme.Text, 0.07f);
                labels[i].SelfModulate = isSelected ? UiTheme.Text : UiTheme.TextDim;
                labels[i].Modulate = UiTheme.Fade(Colors.White, isSelected && listening ? blink : 1f);
            }
        }
    }
}
