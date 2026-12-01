using Godot;

namespace GameHub.Common
{
    public sealed class PointerInput : IPointer
    {
        private const float MoveThreshold = 0.5f;

        public Vector2 Screen { get; private set; }

        public bool Moved { get; private set; }

        public bool Pressed { get; private set; }

        public bool Held { get; private set; }

        public float Scroll { get; private set; }

        public static void ShowCursor(bool visible)
        {
            Input.MouseMode = visible ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Hidden;
        }

        public void Tick()
        {
            Vector2 position = FrameInput.MousePosition;
            Moved = (position - Screen).LengthSquared() > MoveThreshold * MoveThreshold;
            Screen = position;
            Pressed = FrameInput.MousePressed;
            Held = Input.IsMouseButtonPressed(MouseButton.Left);
            Scroll = FrameInput.Scroll;
        }

        public bool IsOver(Control rect)
        {
            return rect.IsVisibleInTree() && rect.GetGlobalRect().HasPoint(Screen);
        }

        public Vector2 LocalIn(Control rect)
        {
            return rect.GetGlobalTransformWithCanvas().AffineInverse() * Screen;
        }
    }
}
