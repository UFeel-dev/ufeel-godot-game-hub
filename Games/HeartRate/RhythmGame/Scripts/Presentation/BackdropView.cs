using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class BackdropView
    {
        private readonly TextureRect dim;
        private readonly TextureRect vignette;
        private readonly TextureRect flash;

        public BackdropView(Node parent, SpriteLibrary sprites)
        {
            dim = Layer("Dim", parent, sprites.Solid);
            vignette = Layer("Vignette", parent, sprites[UiIcon.Vignette]);
            flash = Layer("Flash", parent, sprites[UiIcon.Vignette]);
        }

        public void Paint(Rgba shade, Rgba edges, Rgba pulse)
        {
            dim.SelfModulate = shade.ToColor();
            vignette.SelfModulate = edges.ToColor();
            flash.SelfModulate = pulse.ToColor();
        }

        private static TextureRect Layer(string name, Node parent, Texture2D texture)
        {
            TextureRect image = UiKit.NewImage(name, parent, texture, UiTheme.Clear);
            UiLayout.Stretch(image);
            return image;
        }
    }
}
