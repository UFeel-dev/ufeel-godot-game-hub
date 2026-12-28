using Godot;

namespace GameHub.Common
{
    public static class KeyBinds
    {
        private static readonly KeyBindings Bindings = new(action => (int)Default(action), key => !IsReserved((Key)key));

        /// <summary>Gets a number that changes with the bindings, the keyboard layout and the device used last.</summary>
        public static int Version => Bindings.Version + KeyLayout.Version + PadInput.ActiveVersion;

        public static bool IsCapturing { get; set; }

        public static Key Get(KeyAction action) => (Key)Bindings.Get(action);

        public static KeyAction? Set(KeyAction action, Key key) => Bindings.Set(action, (int)key);

        public static void Reset() => Bindings.Reset();

        public static bool IsReserved(Key key)
        {
            return key is Key.None or Key.Escape or Key.Enter or Key.KpEnter or Key.Backspace
                or Key.Up or Key.Down or Key.Left or Key.Right
                or (>= Key.Key0 and <= Key.Key9) or (>= Key.Kp0 and <= Key.Kp9);
        }

        public static bool Down(KeyAction action)
        {
            return (BoundKey(action) is Key key && FrameInput.KeyDown(key)) || (BoundButton(action) is PadButton button && PadInput.Down(button));
        }

        public static bool Held(KeyAction action)
        {
            return KeyHeld(action) || (BoundButton(action) is PadButton button && PadInput.Held(button));
        }

        public static bool Up(KeyAction action)
        {
            return (BoundKey(action) is Key key && FrameInput.KeyUp(key)) || (BoundButton(action) is PadButton button && PadInput.Up(button));
        }

        /// <summary>Gets the sideways movement: -1 to 1 from the keys, or the gamepad's analog value when no key is held.</summary>
        public static float HorizontalAxis()
        {
            float keys = KeyAxis(KeyAction.MoveLeft, KeyAction.MoveRight, Key.Left, Key.Right);
            return keys != 0f || IsCapturing ? keys : PadInput.Move.X;
        }

        /// <summary>Gets the forward movement: -1 to 1 from the keys, or the gamepad's analog value when no key is held.</summary>
        public static float VerticalAxis()
        {
            float keys = KeyAxis(KeyAction.MoveBack, KeyAction.MoveForward, Key.Down, Key.Up);
            return keys != 0f || IsCapturing ? keys : PadInput.Move.Y;
        }

        /// <summary>Gets the label for the device used last: the gamepad button when bound, otherwise the key.</summary>
        public static string Label(KeyAction action)
        {
            return PadInput.IsActive && PadBindings.Of(action) is PadButton button ? PadInput.Label(button) : KeyLabel(action);
        }

        public static string KeyLabel(KeyAction action)
        {
            return KeyLabel(Get(action));
        }

        public static string PadLabel(KeyAction action)
        {
            return PadInput.IsConnected && PadBindings.Of(action) is PadButton button ? PadInput.Label(button) : string.Empty;
        }

        public static string KeyLabel(Key key)
        {
            switch (key)
            {
                case Key.None:
                    return string.Empty;
                case Key.Left:
                    return KeyHint.Left;
                case Key.Right:
                    return KeyHint.Right;
                case Key.Up:
                    return KeyHint.Up;
                case Key.Down:
                    return KeyHint.Down;
            }

            string name = KeyLayout.Character(key);
            return name.Length == 1 ? name.ToUpperInvariant() : name;
        }

        private static float KeyAxis(KeyAction negative, KeyAction positive, Key negativeArrow, Key positiveArrow)
        {
            float value = 0f;
            if (KeyHeld(negative) || FrameInput.KeyHeld(negativeArrow))
                value--;
            if (KeyHeld(positive) || FrameInput.KeyHeld(positiveArrow))
                value++;
            return value;
        }

        private static bool KeyHeld(KeyAction action)
        {
            return BoundKey(action) is Key key && FrameInput.KeyHeld(key);
        }

        private static Key? BoundKey(KeyAction action)
        {
            Key key = Get(action);
            return IsCapturing || key == Key.None ? null : key;
        }

        private static PadButton? BoundButton(KeyAction action)
        {
            return IsCapturing ? null : PadBindings.Of(action);
        }

        private static Key Default(KeyAction action)
        {
            return action switch
            {
                KeyAction.MoveForward => Key.W,
                KeyAction.MoveBack => Key.S,
                KeyAction.MoveLeft => Key.A,
                KeyAction.MoveRight => Key.D,
                KeyAction.Jump => Key.Space,
                KeyAction.Interact => Key.E,
                KeyAction.Flashlight => Key.T,
                KeyAction.FreeMouse => Key.Tab,
                KeyAction.EyeControl => Key.N,
                KeyAction.HandControl => Key.X,
                KeyAction.FastCarousel => Key.F,
                KeyAction.EnterRoom => Key.Q,
                KeyAction.LevelSelect => Key.L,
                KeyAction.Hint => Key.H,
                KeyAction.RestartListening => Key.V,
                KeyAction.EyeDrivingMode => Key.G,
                KeyAction.UprightCar => Key.R,
                KeyAction.CameraPanel => Key.F1,
                KeyAction.EmotionCalibration => Key.F2,
                KeyAction.EyeTrackingCalibration => Key.F3,
                KeyAction.Microphone => Key.F4,
                KeyAction.ToggleVoiceInput => Key.C,
                KeyAction.StartupCheck => Key.F5,
                KeyAction.DebugOptions => Key.F8,
                KeyAction.HushPreset => Key.M,
                KeyAction.HushStartle => Key.B,
                KeyAction.HushSkip => Key.J,
                KeyAction.HushFreeze => Key.K,
                KeyAction.HushScareNoise => Key.U,
                KeyAction.HushScareLights => Key.I,
                KeyAction.HushScareApparition => Key.O,
                _ => Key.P,
            };
        }
    }
}
