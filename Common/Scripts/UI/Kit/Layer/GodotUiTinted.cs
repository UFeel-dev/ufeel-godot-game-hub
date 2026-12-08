using Godot;

namespace GameHub.Common
{
    public sealed class GodotUiTinted : GodotUiNode, IUiBox, IUiText, IUiIcon
    {
        private readonly SpriteLibrary? sprites;
        private readonly UiKit? kit;
        private UiIcon icon;
        private bool bold;
        private TextAlign align;

        public GodotUiTinted(Control control, UiRect rect, SpriteLibrary? sprites = null, UiIcon icon = UiIcon.None)
            : base(control, rect)
        {
            this.sprites = sprites;
            this.icon = icon;
        }

        public GodotUiTinted(Label label, UiRect rect, UiKit kit, bool bold, TextAlign align)
            : base(label, rect)
        {
            this.kit = kit;
            this.bold = bold;
            this.align = align;
        }

        public Rgba Color
        {
            get => Control.SelfModulate.ToRgba();
            set => Control.SelfModulate = value.ToColor();
        }

        public string Text
        {
            get => ((Label)Control).Text;
            set => ((Label)Control).Text = value;
        }

        public bool Wrap
        {
            get => ((Label)Control).AutowrapMode != TextServer.AutowrapMode.Off;
            set
            {
                Label label = (Label)Control;
                label.AutowrapMode = value ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
                label.TextOverrunBehavior = value ? TextServer.OverrunBehavior.NoTrimming : TextServer.OverrunBehavior.TrimEllipsis;
            }
        }

        public bool Bold
        {
            get => bold;
            set
            {
                bold = value;
                kit?.ApplyFont((Label)Control, value);
            }
        }

        public TextAlign Align
        {
            get => align;
            set
            {
                align = value;
                UiKit.SetAlignment((Label)Control, value);
            }
        }

        public float FontSize
        {
            get => Control.GetThemeFontSize("font_size");
            set => Control.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(value));
        }

        public int Outline
        {
            get => Control.GetThemeConstant("outline_size");
            set
            {
                Control.AddThemeConstantOverride("outline_size", value);
                Control.AddThemeColorOverride("font_outline_color", Colors.Black);
            }
        }

        public UiIcon Icon
        {
            get => icon;
            set
            {
                icon = value;
                ((TextureRect)Control).Texture = sprites?.Icon(value);
            }
        }

        public System.Numerics.Vector2 Measure(string text, float maxWidth = -1f) => UiKit.Measure((Label)Control, text, maxWidth).ToNumerics();
    }
}
