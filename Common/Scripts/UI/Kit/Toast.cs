using Godot;

namespace GameHub.Common
{
    public sealed class Toast : IToast
    {
        public const float DefaultSeconds = 1.6f;

        private const float FadeSeconds = 0.3f;
        private const float PaddingX = 24f;
        private const float PaddingY = 10f;
        private const float MaxTextWidth = 1100f;
        private const float ChipOpacity = 0.8f;
        private const float ChipRadius = 12f;

        private readonly Control root;
        private readonly RichTextLabel text;
        private readonly Vector2 anchor;
        private readonly Vector2 position;

        private float remaining;

        public Toast(UiKit kit, Node parent, Vector2 anchor, float edgeOffset, float size = UiTheme.Small)
        {
            this.anchor = anchor;
            position = new Vector2(0f, anchor.Y > 0.5f ? -edgeOffset : edgeOffset);

            root = UiKit.NewRect("Toast", parent);
            root.Modulate = UiTheme.Fade(Colors.White, 0f);

            Panel chip = kit.NewRounded("Chip", root, UiTheme.Fade(UiTheme.Backdrop, ChipOpacity), ChipRadius);
            UiLayout.Stretch(chip);

            text = kit.NewRichText("Text", root, size, false, TextAlign.Center, UiTheme.Text);
            UiLayout.Stretch(text);
            UiLayout.SetOffsets(text, new Vector2(PaddingX, PaddingY), new Vector2(-PaddingX, -PaddingY));
        }

        public void Show(string message, float seconds = DefaultSeconds)
        {
            text.AutowrapMode = TextServer.AutowrapMode.Off;
            text.Text = message;
            float width = text.GetContentWidth();
            if (width > MaxTextWidth)
            {
                width = MaxTextWidth;
                text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                text.Size = new Vector2(width, text.Size.Y);
            }

            Vector2 size = new(width + (2f * PaddingX), text.GetContentHeight() + (2f * PaddingY));
            UiLayout.Place(root, anchor, anchor, position, size);
            UiLayout.Stretch(text);
            UiLayout.SetOffsets(text, new Vector2(PaddingX, PaddingY), new Vector2(-PaddingX, -PaddingY));
            remaining = seconds + FadeSeconds;
            root.Modulate = Colors.White;
        }

        public void Hide()
        {
            remaining = Mathf.Min(remaining, FadeSeconds);
        }

        public void Tick(float deltaTime)
        {
            remaining -= deltaTime;
            root.Modulate = UiTheme.Fade(Colors.White, Mathf.Clamp(remaining / FadeSeconds, 0f, 1f));
        }
    }
}
