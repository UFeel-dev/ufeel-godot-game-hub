using Godot;

namespace GameHub.Common
{
    public sealed class StatView
    {
        private const float CaptionHeight = 26f;
        private const float CaptionGap = 2f;

        private readonly RichTextLabel value;

        public StatView(UiKit kit, Node parent, string caption, bool alignRight, float valueSize = UiTheme.Heading)
        {
            Root = UiKit.NewRect(caption, parent);
            float valueHeight = valueSize * 1.3f;
            UiLayout.SetSize(Root, new Vector2(UiLayout.GetSize(Root).X, valueHeight + CaptionGap + CaptionHeight));

            value = kit.NewRichText("Value", Root, valueSize, true, alignRight ? TextAlign.BottomRight : TextAlign.BottomLeft, UiTheme.Text);
            UiLayout.Row(value, 0f, valueHeight);
            value.AutowrapMode = TextServer.AutowrapMode.Off;
            value.ClipContents = true;

            Label label = kit.NewText("Caption", Root, UiTheme.Tiny, false, alignRight ? TextAlign.TopRight : TextAlign.TopLeft, UiTheme.TextDim);
            UiLayout.Row(label, valueHeight + CaptionGap, CaptionHeight);
            label.Text = caption;
        }

        public Control Root { get; }

        public float Height => UiLayout.GetSize(Root).Y;

        public void Set(string text)
        {
            value.Text = text;
        }

        public void Set(string text, Color color)
        {
            value.Text = text;
            UiKit.SetColor(value, color);
        }
    }
}
