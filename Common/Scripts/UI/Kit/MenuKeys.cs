using Godot;

namespace GameHub.Common
{
    public static class MenuKeys
    {
        private static ulong backFrame = ulong.MaxValue;

        public static bool Fine()
        {
            return FrameInput.KeyHeld(Key.Shift);
        }

        public static bool Confirm()
        {
            return FrameInput.KeyDown(Key.Enter) || FrameInput.KeyDown(Key.KpEnter);
        }

        public static bool Back()
        {
            ulong frame = Engine.GetProcessFrames();
            if (backFrame == frame || !FrameInput.KeyDown(Key.Escape))
                return false;

            backFrame = frame;
            return true;
        }

        public static bool Up(bool held)
        {
            return held ? FrameInput.KeyHeld(Key.Up) || KeyBinds.Held(KeyAction.MoveForward) : FrameInput.KeyDown(Key.Up) || KeyBinds.Down(KeyAction.MoveForward);
        }

        public static bool Down(bool held)
        {
            return held ? FrameInput.KeyHeld(Key.Down) || KeyBinds.Held(KeyAction.MoveBack) : FrameInput.KeyDown(Key.Down) || KeyBinds.Down(KeyAction.MoveBack);
        }

        public static bool Left()
        {
            return FrameInput.KeyHeld(Key.Left) || KeyBinds.Held(KeyAction.MoveLeft);
        }

        public static bool Right()
        {
            return FrameInput.KeyHeld(Key.Right) || KeyBinds.Held(KeyAction.MoveRight);
        }
    }
}
