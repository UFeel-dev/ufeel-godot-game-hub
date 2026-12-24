using Godot;

namespace GameHub.Common
{
    public sealed class GazeMarker
    {
        private const float Size = 36f;
        private const float Opacity = 0.5f;
        private const float Follow = 8f;

        private readonly TextureRect ring;
        private readonly TextureRect fill;

        private Vector2 anchor = new(0.5f, 0.5f);

        public GazeMarker(UiKit kit, Control canvas)
        {
            ring = UiKit.NewImage("Gaze", canvas, kit.Sprites[UiIcon.Ring], UiTheme.Fade(UiTheme.Accent, Opacity));
            UiLayout.SetSize(ring, Vector2.One * Size);
            fill = UiKit.NewImage("Fill", ring, kit.Sprites[UiIcon.Circle], UiTheme.Fade(UiTheme.Accent, Opacity));
            UiLayout.Place(fill, new Vector2(0.5f, 0.5f), Vector2.Zero, Vector2.One * Size);
            ring.Visible = false;
        }

        /// <param name="point">Normalized to the screen, origin top-left. Null hides the marker.</param>
        public void Set((float X, float Y)? point, float progress, float deltaTime)
        {
            bool wasShown = ring.Visible;
            ring.Visible = point.HasValue;
            if (!point.HasValue)
                return;

            Vector2 target = new(point.Value.X, 1f - point.Value.Y);
            anchor = wasShown ? anchor.Lerp(target, 1f - Mathf.Exp(-Follow * deltaTime)) : target;
            UiLayout.SetAnchors(ring, anchor, anchor);
            UiLayout.SetPosition(ring, Vector2.Zero);
            fill.Scale = Vector2.One * Mathf.Clamp(progress, 0f, 1f);
        }
    }
}
