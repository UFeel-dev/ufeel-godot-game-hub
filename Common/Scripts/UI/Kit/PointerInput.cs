using Godot;

namespace GameHub.Common
{
    public sealed class PointerInput : IUiPointer
    {
        private const float MoveThreshold = 0.5f;

        private Vector2? mousePosition;

        public Vector2 Screen { get; private set; }

        System.Numerics.Vector2 IUiPointer.Screen => new(Screen.X, Screen.Y);

        public bool Moved { get; private set; }

        public bool Pressed { get; private set; }

        public bool Held { get; private set; }

        public float Scroll { get; private set; }

        public static void ShowCursor(bool visible)
        {
            CursorState.Current = visible ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Hidden;
        }

        public void Tick()
        {
            if (CursorState.Current == Input.MouseModeEnum.Visible)
                HandControl.Listen();

            Vector2 position = FrameInput.MousePosition;
            Moved = (position - Screen).LengthSquared() > MoveThreshold * MoveThreshold;
            Screen = position;
            Pressed = FrameInput.MousePressed;
            Held = !AutomatedRun.IsOn && Input.IsMouseButtonPressed(MouseButton.Left);
            Scroll = FrameInput.Scroll;
            if (Pressed || Scroll != 0f || (mousePosition is { } previous && (position - previous).LengthSquared() > MoveThreshold * MoveThreshold))
                HandControl.YieldToMouse();
            mousePosition = position;

            if (HandControl.Point is not { } hand)
                return;

            Vector2 view = FrameInput.ViewSize;
            Screen = new Vector2(hand.X * view.X, hand.Y * view.Y);
            Moved = HandControl.Moved;
            Pressed = HandControl.Pressed;
            Held = HandControl.Held;
        }

        public bool IsOver(Control rect)
        {
            return rect.IsVisibleInTree() && rect.GetGlobalRect().HasPoint(Screen);
        }

        public bool CursorVisible => CursorState.Current == Input.MouseModeEnum.Visible || HandControl.Point != null;

        public bool IsOver(IUiNode node) => node is GodotUiNode target && IsOver(target.Control);

        public float DistanceTo(IUiNode node) => node is GodotUiNode target ? DistanceTo(target.Control) : float.PositiveInfinity;

        public float DistanceTo(Control rect)
        {
            if (!rect.IsVisibleInTree())
                return float.PositiveInfinity;

            Vector2 local = LocalIn(rect);
            return local.DistanceTo(local.Clamp(Vector2.Zero, rect.Size));
        }

        public Vector2 LocalIn(Control rect)
        {
            return rect.GetGlobalTransformWithCanvas().AffineInverse() * Screen;
        }
    }
}
