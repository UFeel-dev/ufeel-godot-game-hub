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
            drawing.Rect = new UiRect(Vector2.Zero, layer.Size);
            Draw(layer.Size);
        }

        public void Close() => layer.Close();

        private static int Wrap(int value, int count) => ((value % count) + count) % count;

        // Keep the offset in the mesh, Godot snaps nodes to whole pixels.
        private void Draw(Vector2 size)
        {
            UiMeshCanvas canvas = drawing.Canvas;
            canvas.View = new UiRect(Vector2.Zero, size);
            canvas.Begin();
            Vector2 origin = new(offset.X, -offset.Y);
            int left = (int)MathF.Floor(origin.X / Cell) - 1;
            int top = (int)MathF.Floor(origin.Y / Cell) - 1;
            int right = (int)MathF.Ceiling((origin.X + size.X) / Cell);
            int bottom = (int)MathF.Ceiling((origin.Y + size.Y) / Cell);
            for (int x = left; x < right; x++)
            {
                for (int y = top; y < bottom; y++)
                {
                    int column = Wrap(x, Columns);
                    int row = Wrap(y, Rows);
                    DrawEdge(canvas, (new Vector2(x + 1, y) * Cell) - origin, true, east[column, row]);
                    DrawEdge(canvas, (new Vector2(x, y + 1) * Cell) - origin, false, south[column, row]);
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
            Vector2 along = vertical ? Vector2.UnitY : Vector2.UnitX;
            Vector2 middle = corner + ((Vector2.One - along) * (WallWidth / 2f));
            Vector2 from = middle + (along * start);
            Vector2 to = from + (along * length);
            canvas.Line(from, to, color, WallWidth, true);
            DrawTip(canvas, from, -along, color);
            DrawTip(canvas, to, along, color);
        }

        private static void DrawTip(UiMeshCanvas canvas, Vector2 end, Vector2 outward, Rgba color)
        {
            Vector2 side = new Vector2(-outward.Y, outward.X) * (WallWidth / 2f);
            Rgba clear = new(color, 0f);
            canvas.Polygon(stackalloc[] { end - side, end + side, end + side + outward, end - side + outward }, stackalloc[] { color, color, clear, clear });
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
