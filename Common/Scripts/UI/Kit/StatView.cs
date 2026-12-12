using Godot;

namespace GameHub.Common
{
    public sealed class StatView
    {
        private const float CaptionScale = 0.5f;

        private readonly RichTextLabel value;
        private readonly string caption;
        private readonly bool captionFirst;

        public StatView(UiKit kit, Node parent, string caption, bool alignRight, float valueSize = UiTheme.Heading, bool captionFirst = false)
        {
            Root = UiKit.NewRect(caption.Length > 0 ? caption : "Stat", parent);
            UiLayout.SetSize(Root, new Vector2(UiLayout.GetSize(Root).X, valueSize * 1.3f));

            value = kit.NewRichText("Value", Root, valueSize, true, alignRight ? TextAlign.BottomRight : TextAlign.BottomLeft, UiTheme.Text);
            UiLayout.Stretch(value);
            value.AutowrapMode = TextServer.AutowrapMode.Off;
            value.ClipContents = true;

            int captionSize = Mathf.RoundToInt(Mathf.Max(UiTheme.Small, valueSize * CaptionScale));
            this.caption = caption.Length == 0 ? string.Empty : $"[font_size={captionSize}][color=#{UiTheme.Hex(UiTheme.TextDim)}]{caption}[/color][/font_size]";
            this.captionFirst = captionFirst;
        }

        public Control Root { get; }

        public float Height => UiLayout.GetSize(Root).Y;

        public void Set(string text)
        {
            value.Text = Compose(text);
        }

        public void Set(string text, Color color)
        {
            value.Text = Compose(text);
            UiKit.SetColor(value, color);
        }

        private string Compose(string text)
        {
            if (caption.Length == 0)
                return text;

            return captionFirst ? $"{caption} {text}" : $"{text} {caption}";
        }
    }
}
