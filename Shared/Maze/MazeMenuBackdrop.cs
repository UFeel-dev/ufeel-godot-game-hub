using System;
using System.Collections.Generic;
using System.Numerics;
using GameHub.Common;

namespace GameHub.Maze
{
    public sealed class MazeMenuBackdrop
    {
        private const int Columns = 40;
        private const int Rows = 24;
        private const float Cell = 60f;
        private const float WallWidth = 5f;
        private const float DoorLength = 36f;
        private const float DoorChance = 0.07f;
        private const float WallStrength = 0.22f;
        private const float DoorStrength = 0.55f;

        private static readonly Vector2 Tile = new(Columns * Cell, Rows * Cell);
        private static readonly Vector2 Drift = new(9.6f, 3.6f);
        private static readonly Rgba Ground = new(0.035f, 0.05f, 0.055f);
        private static readonly Rgba Wall = Ground.Lerp(new Rgba(0.55f, 0.68f, 0.68f), WallStrength);

        private readonly IUiLayer layer;
        private readonly IUiDrawing drawing;
        private readonly Rgba[,] east = new Rgba[Columns, Rows];
        private readonly Rgba[,] south = new Rgba[Columns, Rows];
        private Vector2 size;
        private Vector2 offset;

        public MazeMenuBackdrop(IUiLayers layers, IReadOnlyList<Rgba> doors, Random random)
        {
            layer = layers.Layer(nameof(MazeMenuBackdrop), UiLayerOrder.Hud, false);
            layer.Solid(new UiRect(0f, 0f, 4096f, 4096f), Ground);
            drawing = layer.Drawing(default);
            Carve(doors, random);
            Tick(0f);
        }

        public void Tick(float deltaTime)
        {
            offset += Drift * deltaTime;
            offset = new Vector2(offset.X % Tile.X, offset.Y % Tile.Y);
            bool resized = layer.Size != size;
            size = layer.Size;
            drawing.Rect = new UiRect(new Vector2(-offset.X, offset.Y - Tile.Y), size + Tile);
            if (resized)
                Draw();
        }

        public void Close() => layer.Close();

        private static int Wrap(int value, int count) => ((value % count) + count) % count;

        private void Draw()
        {
            UiMeshCanvas canvas = drawing.Canvas;
            canvas.View = new UiRect(Vector2.Zero, size + Tile);
            canvas.Begin();
            int columns = (int)MathF.Ceiling((size.X + Tile.X) / Cell);
            int rows = (int)MathF.Ceiling((size.Y + Tile.Y) / Cell);
            for (int x = 0; x < columns; x++)
            {
                for (int y = 0; y < rows; y++)
                {
                    DrawEdge(canvas, new Vector2((x + 1) * Cell, y * Cell), true, east[x % Columns, y % Rows]);
                    DrawEdge(canvas, new Vector2(x * Cell, (y + 1) * Cell), false, south[x % Columns, y % Rows]);
                }
            }

            canvas.End();
        }

        private static void DrawEdge(UiMeshCanvas canvas, Vector2 corner, bool vertical, Rgba color)
        {
            if (color.A <= 0f)
                return;

            bool wall = color == Wall;
            float start = wall ? 0f : (Cell - DoorLength) / 2f;
            float length = wall ? Cell + WallWidth : DoorLength;
            canvas.Rect(vertical ? new UiRect(corner.X, corner.Y + start, WallWidth, length) : new UiRect(corner.X + start, corner.Y, length, WallWidth), color);
        }

        private void Carve(IReadOnlyList<Rgba> doors, Random random)
        {
            for (int x = 0; x < Columns; x++)
            {
                for (int y = 0; y < Rows; y++)
                    east[x, y] = south[x, y] = Wall;
            }

            bool[,] visited = new bool[Columns, Rows];
            Stack<(int X, int Y)> path = new();
            List<(int X, int Y)> steps = new();
            path.Push((0, 0));
            visited[0, 0] = true;
            while (path.Count > 0)
            {
                (int x, int y) = path.Peek();
                steps.Clear();
                foreach ((int X, int Y) step in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    if (!visited[Wrap(x + step.X, Columns), Wrap(y + step.Y, Rows)])
                        steps.Add(step);
                }

                if (steps.Count == 0)
                {
                    path.Pop();
                    continue;
                }

                (int stepX, int stepY) = steps[random.Next(steps.Count)];
                (int X, int Y) next = (Wrap(x + stepX, Columns), Wrap(y + stepY, Rows));
                Rgba opening = doors.Count > 0 && random.NextDouble() < DoorChance ? Ground.Lerp(doors[random.Next(doors.Count)], DoorStrength) : Rgba.Transparent;
                (int X, int Y) edge = stepX + stepY > 0 ? (x, y) : next;
                (stepX != 0 ? east : south)[edge.X, edge.Y] = opening;
                visited[next.X, next.Y] = true;
                path.Push(next);
            }
        }
    }
}
