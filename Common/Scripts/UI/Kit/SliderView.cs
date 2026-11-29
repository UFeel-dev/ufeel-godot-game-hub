using Godot;

namespace GameHub.Common
{
    public sealed class SliderView
    {
        private const float Height = 48f;
        private const float LabelWidth = 150f;
        private const float ValueWidth = 80f;
        private const float TrackThickness = 2f;
        private const float KnobSize = 18f;
        private const float FocusedKnobSize = 24f;
        private const float AnimationSpeed = 16f;

        private readonly Label label;
        private readonly Label value;
        private readonly Control track;
        private readonly Control root;
        private readonly TextureRect fill;
        private readonly TextureRect knob;

        private float focus;
        private bool focused;
        private bool dragging;

        public SliderView(UiKit kit, Node parent, string name, float top, float width)
        {
            root = UiKit.NewRect(name, parent);
            UiLayout.Place(root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -top), new Vector2(width, Height));

            label = kit.NewText("Label", root, UiTheme.Body, false, TextAlign.Left, UiTheme.TextDim);
            UiLayout.Place(label, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.Zero, new Vector2(LabelWidth, Height));
            label.Text = name;

            track = kit.NewSolid("Track", root, UiTheme.Line);
            UiLayout.Place(track, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(LabelWidth, 0f), new Vector2(width - LabelWidth - ValueWidth - 16f, TrackThickness));
            fill = kit.NewSolid("Fill", track, UiTheme.Accent);
            UiLayout.Stretch(fill);
            knob = UiKit.NewImage("Knob", track, kit.Sprites.Circle, UiTheme.Text);

            value = kit.NewText("Value", root, UiTheme.Body, true, TextAlign.Right, UiTheme.Text);
            UiLayout.Place(value, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.Zero, new Vector2(ValueWidth, Height));
        }

        public void Set(float normalized, string text, Color color)
        {
            normalized = Mathf.Clamp(normalized, 0f, 1f);
            UiLayout.SetAnchors(fill, Vector2.Zero, new Vector2(normalized, 1f));
            UiLayout.SetOffsetMax(fill, Vector2.Zero);
            fill.SelfModulate = color;
            UiLayout.Place(knob, new Vector2(normalized, 0.5f), Vector2.Zero, Vector2.One * KnobSize);
            value.Text = text;
        }

        public void SetFocus(bool isFocused)
        {
            focused = isFocused;
        }

        public float? Drag(PointerInput mouse)
        {
            if (mouse.Pressed && mouse.IsOver(root))
                dragging = true;
            if (!mouse.Held)
                dragging = false;
            if (!dragging)
                return null;

            return Mathf.Clamp(mouse.LocalIn(track).X / track.Size.X, 0f, 1f);
        }

        public void Tick(float deltaTime)
        {
            focus = Mathf.Lerp(focus, focused ? 1f : 0f, 1f - Mathf.Exp(-AnimationSpeed * deltaTime));
            label.SelfModulate = UiTheme.TextDim.Lerp(UiTheme.Text, focus);
            UiLayout.SetSize(knob, Vector2.One * Mathf.Lerp(KnobSize, FocusedKnobSize, focus));
            knob.SelfModulate = UiTheme.TextDim.Lerp(UiTheme.Text, focus);
        }
    }
}
