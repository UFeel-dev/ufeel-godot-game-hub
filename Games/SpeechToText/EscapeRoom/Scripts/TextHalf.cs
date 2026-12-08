using System.Collections.Generic;
using Godot;

namespace GameHub.EscapeRoom
{
    public partial class TextHalf : Label3D
    {
        private const TextServer.LineBreakFlag WordSmart =
            TextServer.LineBreakFlag.Mandatory | TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Adaptive;

        [Export] private float splitX;
        [Export] private bool keepRight;

        private readonly List<Label3D> lines = new();
        private bool isSplit;

        public void ChangeText(string value)
        {
            Text = value;
            if (isSplit)
                Split();
        }

        public override void _Ready()
        {
            Callable.From(Split).CallDeferred();
        }

        private void Split()
        {
            foreach (Label3D line in lines)
                line.QueueFree();

            lines.Clear();
            isSplit = true;
            Font font = Font ?? ThemeDB.FallbackFont;
            TextParagraph paragraph = new() { Width = Width, BreakFlags = WordSmart };
            paragraph.AddString(Text, font, FontSize);
            float split = (splitX / PixelSize) - Offset.X;
            float top = Offset.Y;
            for (int line = 0; line < paragraph.GetLineCount(); line++)
            {
                Vector2I range = paragraph.GetLineRange(line);
                string text = Text[range.X..range.Y];
                int cut = text.Length;
                float cutX = 0f;
                for (int i = 0; i < text.Length; i++)
                {
                    float start = TextWidth(font, text[..i]);
                    if ((start + TextWidth(font, text[..(i + 1)])) / 2f >= split)
                    {
                        cut = i;
                        cutX = start;
                        break;
                    }
                }

                AddLine(keepRight ? text[cut..] : text[..cut], new Vector2(Offset.X + (keepRight ? cutX : 0f), top));
                top -= paragraph.GetLineSize(line).Y + LineSpacing;
            }

            Text = string.Empty;
        }

        private float TextWidth(Font font, string text)
        {
            return font.GetStringSize(text, HorizontalAlignment.Left, -1f, FontSize).X;
        }

        private void AddLine(string text, Vector2 offset)
        {
            Label3D line = new()
            {
                Text = text,
                Font = Font,
                FontSize = FontSize,
                PixelSize = PixelSize,
                Modulate = Modulate,
                OutlineSize = OutlineSize,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Offset = offset,
            };
            lines.Add(line);
            AddChild(line);
        }
    }
}
