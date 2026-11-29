using Godot;

namespace GameHub.Common
{
    public static class WorldText
    {
        public static void Style(Label3D text, bool isBold, Color color)
        {
            UiKit.Shared.ApplyFont(text, isBold);
            text.Modulate = color;
        }
    }
}
