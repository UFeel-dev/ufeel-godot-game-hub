using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.Maze
{
    public sealed class MazeMenuBackdrop
    {
        private const int Columns = 40;
        private const int Rows = 24;
        private const int CellPixels = 32;
        private const int WallPixels = 3;
        private const float DoorChance = 0.07f;
        private const float DoorLength = 0.6f;
        private const float WallStrength = 0.22f;
        private const float DoorStrength = 0.55f;
        private const float VisibleWidth = 0.8f;
        private static readonly Vector2 Drift = new(0.004f, 0.0025f);
        private static readonly Color Ground = new(0.035f, 0.05f, 0.055f, 1f);
        private static readonly Color WallColor = new(0.55f, 0.68f, 0.68f, 1f);

        private const string Shader = "res://Games/Emotions/Maze/Shaders/MazeBackdrop.gdshader";

        private readonly TextureRect image;
        private readonly ShaderMaterial material;
        private readonly Texture2D texture;
        private Vector2 offset;

        public MazeMenuBackdrop(UiKit kit, Control parent, IReadOnlyList<EmotionInfo> doorColors)
        {
            texture = Paint(doorColors);
            material = new ShaderMaterial { Shader = GD.Load<Shader>(Shader) };
            image = UiKit.NewImage("Backdrop", parent, texture, Colors.White);
            image.Material = material;
            image.TextureRepeat = CanvasItem.TextureRepeatEnum.Enabled;
            UiLayout.Stretch(image);

            TextureRect vignette = UiKit.NewImage("Vignette", parent, kit.Sprites.Vignette, UiTheme.Backdrop);
            UiLayout.Stretch(vignette);
        }

        public void Tick(float deltaTime)
        {
            Vector2 size = image.Size;
            float height = size.X > 0f ? VisibleWidth * size.Y / size.X * texture.GetWidth() / texture.GetHeight() : VisibleWidth;
            offset += Drift * deltaTime;
            offset.X %= 1f;
            offset.Y %= 1f;
            material.SetShaderParameter("offset", new Vector2(offset.X, -offset.Y));
            material.SetShaderParameter("scale", new Vector2(VisibleWidth, height));
        }

        private static ImageTexture Paint(IReadOnlyList<EmotionInfo> doorColors)
        {
            bool[,] east = new bool[Columns, Rows];
            bool[,] north = new bool[Columns, Rows];
            Carve(east, north);

            const int width = Columns * CellPixels;
            const int height = Rows * CellPixels;
            Color[] pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = Ground;

            Color wall = Ground.Lerp(WallColor, WallStrength);
            for (int x = 0; x < Columns; x++)
            {
                for (int y = 0; y < Rows; y++)
                {
                    int left = x * CellPixels;
                    int bottom = y * CellPixels;
                    DrawEdge(pixels, width, height, left + CellPixels, bottom, false, east[x, y], wall, doorColors);
                    DrawEdge(pixels, width, height, left, bottom + CellPixels, true, north[x, y], wall, doorColors);
                }
            }

            return Pixels.ToTexture(width, height, pixels, false);
        }

        private static void DrawEdge(Color[] pixels, int width, int height, int x, int y, bool horizontal, bool open, Color wall, IReadOnlyList<EmotionInfo> doorColors)
        {
            int start = 0;
            int length = CellPixels + WallPixels;
            Color color = wall;
            if (open)
            {
                if (doorColors.Count == 0 || GD.Randf() >= DoorChance)
                    return;

                Color emotion = doorColors[GD.RandRange(0, doorColors.Count - 1)].Color;
                color = Ground.Lerp(emotion, DoorStrength);
                length = Mathf.RoundToInt(CellPixels * DoorLength);
                start = (CellPixels - length) / 2;
            }

            for (int along = start; along < start + length; along++)
            {
                for (int across = 0; across < WallPixels; across++)
                {
                    int px = horizontal ? x + along : x + across;
                    int py = horizontal ? y + across : y + along;
                    pixels[(Mod(py, height) * width) + Mod(px, width)] = color;
                }
            }
        }

        private static void Carve(bool[,] east, bool[,] north)
        {
            bool[,] visited = new bool[Columns, Rows];
            Stack<Vector2I> stack = new();
            List<Direction> open = new(4);
            stack.Push(Vector2I.Zero);
            visited[0, 0] = true;
            while (stack.Count > 0)
            {
                Vector2I current = stack.Peek();
                open.Clear();
                foreach (Direction direction in MazeGrid.Directions)
                {
                    Vector2I next = Wrap(current + MazeGrid.OffsetOf(direction));
                    if (!visited[next.X, next.Y])
                        open.Add(direction);
                }

                if (open.Count == 0)
                {
                    stack.Pop();
                    continue;
                }

                Direction side = open[GD.RandRange(0, open.Count - 1)];
                Vector2I target = Wrap(current + MazeGrid.OffsetOf(side));
                switch (side)
                {
                    case Direction.East:
                        east[current.X, current.Y] = true;
                        break;
                    case Direction.West:
                        east[target.X, target.Y] = true;
                        break;
                    case Direction.North:
                        north[current.X, current.Y] = true;
                        break;
                    default:
                        north[target.X, target.Y] = true;
                        break;
                }

                visited[target.X, target.Y] = true;
                stack.Push(target);
            }
        }

        private static Vector2I Wrap(Vector2I cell) => new(Mod(cell.X, Columns), Mod(cell.Y, Rows));

        private static int Mod(int value, int modulus) => ((value % modulus) + modulus) % modulus;
    }
}
