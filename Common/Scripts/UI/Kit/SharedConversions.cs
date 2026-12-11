using Godot;

namespace GameHub.Common
{
    public static class SharedConversions
    {
        public static Color ToColor(this Rgba color) => new(color.R, color.G, color.B, color.A);

        public static Color? ToColor(this Rgba? color) => color is Rgba value ? value.ToColor() : null;

        public static Rgba ToRgba(this Color color) => new(color.R, color.G, color.B, color.A);

        public static Vector2 ToGodot(this System.Numerics.Vector2 vector) => new(vector.X, vector.Y);

        public static System.Numerics.Vector2 ToNumerics(this Vector2 vector) => new(vector.X, vector.Y);

        public static Vector3 ToGodot(this System.Numerics.Vector3 vector) => new(vector.X, vector.Y, vector.Z);

        public static System.Numerics.Vector3 ToNumerics(this Vector3 vector) => new(vector.X, vector.Y, vector.Z);

        public static Rect2 ToRect2(this UiRect rect) => new(rect.X, rect.Y, rect.Width, rect.Height);
    }
}
