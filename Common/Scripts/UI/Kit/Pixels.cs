using Godot;

namespace GameHub.Common
{
    public static class Pixels
    {
        public static ImageTexture ToTexture(PixelImage image)
        {
            int width = image.Width;
            int height = image.Height;
            byte[] data = new byte[width * height * 4];
            for (int y = 0; y < height; y++)
            {
                int row = (height - 1 - y) * width;
                for (int x = 0; x < width; x++)
                {
                    Rgba color = image[x, y];
                    int index = (row + x) * 4;
                    data[index] = Channel(color.R);
                    data[index + 1] = Channel(color.G);
                    data[index + 2] = Channel(color.B);
                    data[index + 3] = Channel(color.A);
                }
            }

            Image texture = Image.CreateFromData(width, height, false, Image.Format.Rgba8, data);
            texture.GenerateMipmaps();
            return ImageTexture.CreateFromImage(texture);
        }

        private static byte Channel(float value)
        {
            return (byte)Mathf.RoundToInt(Mathf.Clamp(value, 0f, 1f) * 255f);
        }
    }
}
