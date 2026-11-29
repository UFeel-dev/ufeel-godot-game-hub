using Godot;

namespace GameHub.Common
{
    public static class UiLayout
    {
        public static void Stretch(Control rect, float inset = 0f)
        {
            SetAnchors(rect, Vector2.Zero, Vector2.One);
            SetPivot(rect, new Vector2(0.5f, 0.5f));
            SetOffsets(rect, new Vector2(inset, inset), new Vector2(-inset, -inset));
        }

        public static void Place(Control rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Place(rect, anchor, anchor, position, size);
        }

        public static void Place(Control rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            SetAnchors(rect, anchor, anchor);
            SetPivot(rect, pivot);
            Vector2 min = position - (size * pivot);
            SetOffsets(rect, min, min + size);
        }

        public static void Row(Control rect, float top, float height)
        {
            SetAnchors(rect, new Vector2(0f, 1f), Vector2.One);
            SetPivot(rect, new Vector2(0.5f, 1f));
            SetOffsets(rect, new Vector2(0f, -top - height), new Vector2(0f, -top));
        }

        public static void SetAnchors(Control rect, Vector2 min, Vector2 max)
        {
            rect.AnchorLeft = min.X;
            rect.AnchorRight = max.X;
            rect.AnchorTop = 1f - max.Y;
            rect.AnchorBottom = 1f - min.Y;
        }

        public static void SetPivot(Control rect, Vector2 pivot)
        {
            rect.PivotOffsetRatio = new Vector2(pivot.X, 1f - pivot.Y);
        }

        public static Vector2 GetOffsetMin(Control rect)
        {
            return new Vector2(rect.OffsetLeft, -rect.OffsetBottom);
        }

        public static Vector2 GetOffsetMax(Control rect)
        {
            return new Vector2(rect.OffsetRight, -rect.OffsetTop);
        }

        public static void SetOffsetMin(Control rect, Vector2 min)
        {
            rect.OffsetLeft = min.X;
            rect.OffsetBottom = -min.Y;
        }

        public static void SetOffsetMax(Control rect, Vector2 max)
        {
            rect.OffsetRight = max.X;
            rect.OffsetTop = -max.Y;
        }

        public static void SetOffsets(Control rect, Vector2 min, Vector2 max)
        {
            SetOffsetMin(rect, min);
            SetOffsetMax(rect, max);
        }

        public static Vector2 GetSize(Control rect)
        {
            return GetOffsetMax(rect) - GetOffsetMin(rect);
        }

        public static void SetSize(Control rect, Vector2 size)
        {
            Vector2 position = GetPosition(rect);
            Vector2 min = position - (size * Pivot(rect));
            SetOffsets(rect, min, min + size);
        }

        public static Vector2 GetPosition(Control rect)
        {
            return GetOffsetMin(rect) + (GetSize(rect) * Pivot(rect));
        }

        public static void SetPosition(Control rect, Vector2 position)
        {
            Vector2 min = position - (GetSize(rect) * Pivot(rect));
            SetOffsets(rect, min, min + GetSize(rect));
        }

        public static void SetRotation(Control rect, float degrees)
        {
            rect.RotationDegrees = -degrees;
        }

        private static Vector2 Pivot(Control rect)
        {
            return new Vector2(rect.PivotOffsetRatio.X, 1f - rect.PivotOffsetRatio.Y);
        }
    }
}
