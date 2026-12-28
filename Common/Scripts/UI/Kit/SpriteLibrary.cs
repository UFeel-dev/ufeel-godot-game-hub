using System.Collections.Generic;
using System.Linq;
using Godot;

namespace GameHub.Common
{
    public sealed class SpriteLibrary
    {
        private readonly ImageTexture atlas;
        private readonly Dictionary<UiIcon, Texture2D> icons = new();

        public SpriteLibrary()
        {
            IReadOnlyList<byte> opacity = new UiAtlas().Opacity;
            byte[] pixels = Enumerable.Repeat(byte.MaxValue, UiAtlas.Size * UiAtlas.Size * 4).ToArray();
            for (int i = 0; i < opacity.Count; i++)
            {
                int row = UiAtlas.Size - 1 - (i / UiAtlas.Size);
                pixels[(((row * UiAtlas.Size) + (i % UiAtlas.Size)) * 4) + 3] = opacity[i];
            }

            atlas = ImageTexture.CreateFromImage(Image.CreateFromData(UiAtlas.Size, UiAtlas.Size, false, Image.Format.Rgba8, pixels));
            Solid = Create(UiAtlas.Solid);
        }

        public Texture2D Solid { get; }

        public Texture2D this[UiIcon icon]
        {
            get
            {
                if (UiAtlas.AreaOf(icon) is not UiAtlasArea area)
                    return Solid;

                if (!icons.TryGetValue(icon, out Texture2D? texture))
                    icons[icon] = texture = Create(area);
                return texture;
            }
        }

        private AtlasTexture Create(UiAtlasArea area)
        {
            return new AtlasTexture
            {
                Atlas = atlas,
                Region = new Rect2(area.X, UiAtlas.Size - area.Y - area.Height, area.Width, area.Height),
            };
        }
    }
}
