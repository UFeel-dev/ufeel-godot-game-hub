using Godot;

namespace GameHub.Common
{
    public static class UiBox
    {
        public static void Set(Control rect, float x, float y, float width, float height)
        {
            rect.AnchorLeft = 0f;
            rect.AnchorTop = 0f;
            rect.AnchorRight = 0f;
            rect.AnchorBottom = 0f;
            rect.PivotOffsetRatio = Vector2.Zero;
            rect.OffsetLeft = x;
            rect.OffsetTop = y;
            rect.OffsetRight = x + width;
            rect.OffsetBottom = y + height;
        }

        public static void Set(Control rect, Rect2 area)
        {
            Set(rect, area.Position.X, area.Position.Y, area.Size.X, area.Size.Y);
        }

        public static Rect2 Centered(Vector2 container, Vector2 size)
        {
            return new Rect2((container - size) / 2f, size);
        }
    }
}
