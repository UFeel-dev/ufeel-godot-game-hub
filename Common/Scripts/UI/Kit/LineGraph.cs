using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    public sealed partial class LineGraph : Control
    {
        private readonly List<Vector2> points = new();

        private float thickness;
        private Color color = Colors.White;

        public static LineGraph Create(Control area, float thickness)
        {
            LineGraph graph = new() { Name = "Line", MouseFilter = MouseFilterEnum.Ignore, FocusMode = FocusModeEnum.None, thickness = thickness };
            area.AddChild(graph);
            UiLayout.Stretch(graph);
            return graph;
        }

        public void SetPoints(IReadOnlyList<Vector2> normalized, Color lineColor)
        {
            points.Clear();
            points.AddRange(normalized);
            color = lineColor;
            QueueRedraw();
        }

        public override void _Draw()
        {
            Vector2 size = Size;
            for (int i = 1; i < points.Count; i++)
            {
                Vector2 from = points[i - 1];
                Vector2 to = points[i];
                if (float.IsNaN(from.Y) || float.IsNaN(to.Y))
                    continue;

                DrawLine(ToLocal(from, size), ToLocal(to, size), color, thickness, true);
            }
        }

        private static Vector2 ToLocal(Vector2 normalized, Vector2 size)
        {
            return new Vector2(normalized.X * size.X, (1f - normalized.Y) * size.Y);
        }
    }
}
