using Godot;

namespace GameHub.Common
{
    public static class Pixels
    {
        public static ImageTexture ToTexture(int width, int height, Color[] bottomUp, bool mipmaps)
        {
            byte[] data = new byte[width * height * 4];
            for (int y = 0; y < height; y++)
            {
                int row = (height - 1 - y) * width;
                for (int x = 0; x < width; x++)
                {
                    Color color = bottomUp[(y * width) + x];
                    int index = (row + x) * 4;
                    data[index] = Channel(color.R);
                    data[index + 1] = Channel(color.G);
                    data[index + 2] = Channel(color.B);
                    data[index + 3] = Channel(color.A);
                }
            }

            Image image = Image.CreateFromData(width, height, false, Image.Format.Rgba8, data);
            if (mipmaps)
                image.GenerateMipmaps();
            return ImageTexture.CreateFromImage(image);
        }

        private static byte Channel(float value)
        {
            return (byte)Mathf.RoundToInt(Mathf.Clamp(value, 0f, 1f) * 255f);
        }
    }
}
