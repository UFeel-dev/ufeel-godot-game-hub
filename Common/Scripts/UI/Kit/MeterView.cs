using Godot;

namespace GameHub.Common
{
    public sealed class MeterView
    {
        public const float Height = 40f;

        private const float TrackThickness = 6f;
        private const float Gap = 16f;
        private const float AnimationSpeed = 12f;

        private readonly Label label;
        private readonly Label value;
        private readonly TextureRect fill;

        private float shown;
        private float target;
        private bool emphasized;

        public MeterView(UiKit kit, Node parent, float width, float labelWidth, float valueWidth)
        {
            Root = UiKit.NewRect("Meter", parent);
            UiLayout.SetSize(Root, new Vector2(width, Height));

            label = kit.NewText("Label", Root, UiTheme.Body, false, TextAlign.Left, UiTheme.TextDim);
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            UiLayout.Place(label, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.Zero, new Vector2(labelWidth - Gap, Height));

            TextureRect track = kit.NewSolid("Track", Root, UiTheme.Fade(UiTheme.Text, 0.2f));
            UiLayout.Place(track, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(labelWidth, 0f), new Vector2(width - labelWidth - valueWidth - Gap, TrackThickness));
            fill = kit.NewSolid("Fill", track, UiTheme.Accent);
            UiLayout.Stretch(fill);

            value = kit.NewText("Value", Root, UiTheme.Body, true, TextAlign.Right, UiTheme.TextDim);
            UiLayout.Place(value, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.Zero, new Vector2(valueWidth, Height));

            Apply();
        }

        public Control Root { get; }

        public void SetLabel(string text)
        {
            label.Text = text;
        }

        public void Set(float normalized, string text, Color color, bool snap = false)
        {
            target = Mathf.Clamp(normalized, 0f, 1f);
            if (snap)
                shown = target;
            value.Text = text;
            fill.SelfModulate = color;
            Apply();
        }

        public void SetEmphasis(bool isEmphasized)
        {
            emphasized = isEmphasized;
            Apply();
        }

        public void Tick(float deltaTime)
        {
            shown = Mathf.Lerp(shown, target, 1f - Mathf.Exp(-AnimationSpeed * deltaTime));
            Apply();
        }

        private void Apply()
        {
            UiLayout.SetAnchors(fill, Vector2.Zero, new Vector2(shown, 1f));
            UiLayout.SetOffsetMax(fill, Vector2.Zero);
            label.SelfModulate = emphasized ? UiTheme.Text : UiTheme.TextDim;
            value.SelfModulate = emphasized ? UiTheme.Text : UiTheme.TextDim;
        }
    }
}
