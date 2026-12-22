using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    public sealed class TabStrip : ITabStrip
    {
        private const float TextInset = 22f;
        private const float Gap = 36f;
        private const float UnderlineHeight = 3f;
        private const float AnimationSpeed = 18f;

        private readonly List<Label> labels = new();
        private readonly List<TextureRect> underlines = new();
        private readonly List<float> selection = new();
        private readonly PointerPick pick = new(30f);

        public TabStrip(UiKit kit, Control parent, float height, IReadOnlyList<string> names)
        {
            TextureRect line = kit.NewSolid("Line", parent, UiTheme.Line);
            UiLayout.SetAnchors(line, Vector2.Zero, new Vector2(1f, 0f));
            UiLayout.SetOffsets(line, Vector2.Zero, new Vector2(0f, 1f));

            float x = TextInset;
            foreach (string name in names)
            {
                Label label = kit.NewText(name, parent, UiTheme.Body, true, TextAlign.Center, UiTheme.TextDim);
                label.Text = name;
                float width = UiKit.Measure(label, name).X;
                UiLayout.Place(label, Vector2.Zero, Vector2.Zero, new Vector2(x, UnderlineHeight), new Vector2(width, height - UnderlineHeight));

                TextureRect underline = kit.NewSolid("Underline", parent, UiTheme.Accent);
                UiLayout.Place(underline, Vector2.Zero, Vector2.Zero, new Vector2(x, 0f), new Vector2(width, UnderlineHeight));

                labels.Add(label);
                underlines.Add(underline);
                selection.Add(0f);
                x += width + Gap;
            }

            Animate(1f);
        }

        public int Selected { get; private set; }

        public bool PlaysSounds { get; set; } = true;

        void ITabStrip.Layout()
        {
        }

        public void Select(int index)
        {
            Selected = Mathf.Clamp(index, 0, labels.Count - 1);
            Animate(1f);
        }

        void ITabStrip.SelectTab(int index) => Select(index);

        bool ITabStrip.HandleInput(IPointer mouse) => HandleInput((PointerInput)mouse);

        public bool HandleInput(PointerInput mouse)
        {
            int next = Selected;
            bool previous = PadInput.Down(PadBindings.PreviousTab) || (FrameInput.KeyDown(Key.Tab) && FrameInput.KeyHeld(Key.Shift));
            if (previous || FrameInput.KeyDown(Key.Tab) || PadInput.Down(PadBindings.NextTab))
                next = (Selected + (previous ? labels.Count - 1 : 1)) % labels.Count;
            else if (mouse.Pressed)
                next = Pick(mouse);

            if (next == Selected)
                return false;

            Selected = next;
            if (PlaysSounds)
                GameSounds.Play(SoundCue.MenuMove);
            return true;
        }

        public void Tick(float deltaTime)
        {
            Animate(1f - Mathf.Exp(-AnimationSpeed * deltaTime));
        }

        private int Pick(PointerInput mouse)
        {
            pick.Clear();
            for (int i = 0; i < labels.Count; i++)
                pick.Offer(i, mouse.DistanceTo(labels[i]));
            return pick.Index < 0 ? Selected : pick.Index;
        }

        private void Animate(float blend)
        {
            for (int i = 0; i < labels.Count; i++)
            {
                selection[i] = Mathf.Lerp(selection[i], i == Selected ? 1f : 0f, blend);
                labels[i].SelfModulate = UiTheme.TextFaint.Lerp(UiTheme.Text, selection[i]);
                underlines[i].SelfModulate = UiTheme.Fade(UiTheme.Accent, selection[i]);
            }
        }
    }
}
