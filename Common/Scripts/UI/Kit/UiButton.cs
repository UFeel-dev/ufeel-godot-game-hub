using Godot;

namespace GameHub.Common
{
    public sealed class UiButton
    {
        public const float DefaultPadding = 12f;

        private const float AnimationSpeed = 18f;
        private const float Radius = 7f;

        private readonly Panel background;
        private readonly Label label;
        private float hover;

        public UiButton(UiKit kit, Node parent, string text, float fontSize = UiTheme.Tiny)
        {
            background = kit.NewRounded("Button", parent, UiTheme.Fade(UiTheme.Text, 0.08f), Radius);
            label = kit.NewText("Label", background, fontSize, true, TextAlign.Center, UiTheme.TextDim);
            UiLayout.Stretch(label);
            label.TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming;
            label.Text = text;
            Paint();
        }

        public Control Root => background;

        public bool Enabled { get; set; } = true;

        public bool Active { get; set; }

        public Color Accent { get; set; } = UiTheme.Accent;

        public bool Visible
        {
            get => background.Visible;
            set => background.Visible = value;
        }

        public string Text
        {
            get => label.Text;
            set => label.Text = value;
        }

        public float PreferredWidth(float padding = DefaultPadding)
        {
            return UiKit.Measure(label, label.Text).X + (2f * padding);
        }

        public bool IsHovered(PointerInput mouse)
        {
            return Enabled && mouse.IsOver(background);
        }

        public bool Clicked(PointerInput mouse)
        {
            return mouse.Pressed && IsHovered(mouse);
        }

        public void Tick(float deltaTime, PointerInput? mouse)
        {
            bool hovered = mouse != null && IsHovered(mouse);
            hover = Mathf.Lerp(hover, hovered ? 1f : 0f, 1f - Mathf.Exp(-AnimationSpeed * deltaTime));
            Paint();
        }

        private void Paint()
        {
            if (!Enabled)
            {
                background.SelfModulate = UiTheme.Fade(UiTheme.Text, 0.04f);
                label.SelfModulate = UiTheme.TextFaint;
                return;
            }

            Color idle = Active ? UiTheme.Fade(Accent, 0.3f) : UiTheme.Fade(UiTheme.Text, 0.08f);
            background.SelfModulate = idle.Lerp(UiTheme.Fade(Accent, 0.45f), hover);
            label.SelfModulate = Active ? UiTheme.Text : UiTheme.TextDim.Lerp(UiTheme.Text, hover);
        }
    }
}
