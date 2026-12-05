using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorGazeZone : Control
    {
        private const float LineWidth = 2f;
        private const float Opacity = 0.18f;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            SetAnchorsPreset(LayoutPreset.FullRect);
        }

        public override void _Draw()
        {
            Vector2 size = Size;
            Vector2 half = size * SurvivorGazeGrid.CenterHalfSize / 2f;
            DrawRect(new Rect2((size / 2f) - half, half * 2f), UiTheme.Fade(UiTheme.Text, Opacity), false, LineWidth);
        }
    }
}
