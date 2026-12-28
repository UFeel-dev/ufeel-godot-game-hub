using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    public sealed class UiKit
    {
        private const float ShadeLength = 4000f;
        private static readonly Vector2 DefaultSize = new(100f, 100f);
        private const string RegularFontPath = "res://ThirdParty/BarlowSemiCondensed/BarlowSemiCondensed-Regular.ttf";
        private const string BoldFontPath = "res://ThirdParty/BarlowSemiCondensed/BarlowSemiCondensed-SemiBold.ttf";

        private static UiKit? shared;

        private readonly Dictionary<int, StyleBoxFlat> roundedStyles = new();

        private UiKit(SpriteLibrary sprites, Font regular, Font bold)
        {
            Sprites = sprites;
            Regular = regular;
            Bold = bold;
        }

        public static UiKit Shared => shared ??= new UiKit(new SpriteLibrary(), GD.Load<Font>(RegularFontPath), GD.Load<Font>(BoldFontPath));

        public SpriteLibrary Sprites { get; }

        public Font Regular { get; }

        public Font Bold { get; }

        public static Control NewRect(string name, Node parent)
        {
            Control rect = new() { Name = name, MouseFilter = Control.MouseFilterEnum.Ignore, FocusMode = Control.FocusModeEnum.None };
            return Attach(rect, parent);
        }

        public static TextureRect NewImage(string name, Node parent, Texture2D sprite, Color color)
        {
            TextureRect image = new()
            {
                Name = name,
                Texture = sprite,
                SelfModulate = color,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                FocusMode = Control.FocusModeEnum.None,
            };
            return Attach(image, parent);
        }

        public static Vector2 Measure(Label text, string value, float maxWidth = -1f)
        {
            Font font = text.GetThemeFont("font");
            int size = text.GetThemeFontSize("font_size");
            return maxWidth > 0f
                ? font.GetMultilineStringSize(value, HorizontalAlignment.Left, maxWidth, size)
                : font.GetStringSize(value, HorizontalAlignment.Left, -1f, size);
        }

        public TextureRect NewSolid(string name, Node parent, Color color)
        {
            return NewImage(name, parent, Sprites.Solid, color);
        }

        public Panel NewRounded(string name, Node parent, Color color, float radius)
        {
            int corner = Mathf.RoundToInt(radius);
            if (!roundedStyles.TryGetValue(corner, out StyleBoxFlat? style))
            {
                style = new StyleBoxFlat
                {
                    BgColor = Colors.White,
                    CornerRadiusTopLeft = corner,
                    CornerRadiusTopRight = corner,
                    CornerRadiusBottomLeft = corner,
                    CornerRadiusBottomRight = corner,
                    AntiAliasing = true,
                };
                roundedStyles[corner] = style;
            }

            Panel panel = new() { Name = name, SelfModulate = color, MouseFilter = Control.MouseFilterEnum.Ignore, FocusMode = Control.FocusModeEnum.None };
            panel.AddThemeStyleboxOverride("panel", style);
            return Attach(panel, parent);
        }

        public TextureRect NewShade(string name, Node parent, Side edge, float depth, float opacity)
        {
            (Vector2 anchor, float angle) = edge switch
            {
                Side.Bottom => (new Vector2(0.5f, 0f), 0f),
                Side.Top => (new Vector2(0.5f, 1f), 180f),
                Side.Left => (new Vector2(0f, 0.5f), -90f),
                _ => (new Vector2(1f, 0.5f), 90f),
            };

            TextureRect image = NewImage(name, parent, Sprites[UiIcon.Fade], UiTheme.Fade(UiTheme.Backdrop, opacity));
            Vector2 inward = (new Vector2(0.5f, 0.5f) - anchor).Normalized();
            UiLayout.Place(image, anchor, new Vector2(0.5f, 0.5f), inward * (depth / 2f), new Vector2(ShadeLength, depth));
            UiLayout.SetRotation(image, angle);
            return image;
        }

        public Label NewText(string name, Node parent, float size, bool isBold, TextAlign alignment, Color color)
        {
            Label text = new()
            {
                Name = name,
                SelfModulate = color,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                FocusMode = Control.FocusModeEnum.None,
                AutowrapMode = TextServer.AutowrapMode.Off,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            };
            ApplyFont(text, isBold);
            text.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(size));
            SetAlignment(text, alignment);
            return Attach(text, parent);
        }

        public RichTextLabel NewRichText(string name, Node parent, float size, bool isBold, TextAlign alignment, Color color)
        {
            RichTextLabel text = new()
            {
                Name = name,
                BbcodeEnabled = true,
                FitContent = true,
                ScrollActive = false,
                AutowrapMode = TextServer.AutowrapMode.Off,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                FocusMode = Control.FocusModeEnum.None,
            };
            SetColor(text, color);
            text.AddThemeFontOverride("normal_font", isBold ? Bold : Regular);
            text.AddThemeFontOverride("bold_font", Bold);
            int fontSize = Mathf.RoundToInt(size);
            text.AddThemeFontSizeOverride("normal_font_size", fontSize);
            text.AddThemeFontSizeOverride("bold_font_size", fontSize);
            (HorizontalAlignment horizontal, VerticalAlignment vertical) = Alignment(alignment);
            text.HorizontalAlignment = horizontal;
            text.VerticalAlignment = vertical;
            return Attach(text, parent);
        }

        public static void SetColor(RichTextLabel text, Color color)
        {
            text.AddThemeColorOverride("default_color", color);
        }

        public void ApplyFont(Label text, bool isBold)
        {
            text.AddThemeFontOverride("font", isBold ? Bold : Regular);
        }

        public void ApplyFont(Label3D text, bool isBold)
        {
            text.Font = isBold ? Bold : Regular;
        }

        public static void SetAlignment(Label text, TextAlign alignment)
        {
            (HorizontalAlignment horizontal, VerticalAlignment vertical) = Alignment(alignment);
            text.HorizontalAlignment = horizontal;
            text.VerticalAlignment = vertical;
            text.GrowHorizontal = horizontal switch
            {
                HorizontalAlignment.Left => Control.GrowDirection.End,
                HorizontalAlignment.Right => Control.GrowDirection.Begin,
                _ => Control.GrowDirection.Both,
            };
            text.GrowVertical = vertical switch
            {
                VerticalAlignment.Top => Control.GrowDirection.End,
                VerticalAlignment.Bottom => Control.GrowDirection.Begin,
                _ => Control.GrowDirection.Both,
            };
        }

        private static T Attach<T>(T rect, Node parent)
            where T : Control
        {
            UiLayout.Place(rect, new Vector2(0.5f, 0.5f), Vector2.Zero, DefaultSize);
            parent.AddChild(rect);
            return rect;
        }

        private static (HorizontalAlignment Horizontal, VerticalAlignment Vertical) Alignment(TextAlign alignment)
        {
            return alignment switch
            {
                TextAlign.TopLeft => (HorizontalAlignment.Left, VerticalAlignment.Top),
                TextAlign.Top => (HorizontalAlignment.Center, VerticalAlignment.Top),
                TextAlign.TopRight => (HorizontalAlignment.Right, VerticalAlignment.Top),
                TextAlign.Left => (HorizontalAlignment.Left, VerticalAlignment.Center),
                TextAlign.Center => (HorizontalAlignment.Center, VerticalAlignment.Center),
                TextAlign.Right => (HorizontalAlignment.Right, VerticalAlignment.Center),
                TextAlign.BottomLeft => (HorizontalAlignment.Left, VerticalAlignment.Bottom),
                TextAlign.Bottom => (HorizontalAlignment.Center, VerticalAlignment.Bottom),
                _ => (HorizontalAlignment.Right, VerticalAlignment.Bottom),
            };
        }
    }
}
