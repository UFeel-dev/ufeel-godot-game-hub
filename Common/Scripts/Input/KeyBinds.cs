using System;
using Godot;

namespace GameHub.Common
{
    public static class KeyBinds
    {
        private const string Prefix = "GameHub.Keys.";

        private static readonly KeyAction[] AllActions = Enum.GetValues<KeyAction>();

        private static Key[]? keys;
        private static int version;

        public static int Version => version + KeyLayout.Version;

        public static int Count => AllActions.Length;

        public static bool IsCapturing { get; set; }

        public static string Name(KeyAction action)
        {
            return action switch
            {
                KeyAction.MoveForward => "Move forward",
                KeyAction.MoveBack => "Move back",
                KeyAction.MoveLeft => "Move left",
                KeyAction.MoveRight => "Move right",
                KeyAction.Interact => "Interact",
                KeyAction.Flashlight => "Flashlight",
                KeyAction.FreeMouse => "Free the mouse",
                KeyAction.EyeControl => "Eye control (hub)",
                KeyAction.FastCarousel => "Fast carousel (hub)",
                KeyAction.LevelSelect => "Level select (Maze)",
                KeyAction.Hint => "Hint (Escape Room)",
                KeyAction.RestartListening => "Listen again (Escape Room)",
                KeyAction.EyeDrivingMode => "Eye driving mode (Car)",
                KeyAction.UprightCar => "Back on the wheels (Car)",
                KeyAction.CameraPanel => "Camera panel",
                KeyAction.EmotionCalibration => "Emotion calibration",
                KeyAction.EyeTrackingCalibration => "Eye-tracking calibration",
                KeyAction.Microphone => "Microphone",
                _ => "Startup check",
            };
        }

        public static Key Get(KeyAction action)
        {
            return Load()[(int)action];
        }

        public static KeyAction? Set(KeyAction action, Key key)
        {
            Key previous = Get(action);
            KeyAction? swapped = null;
            foreach (KeyAction other in AllActions)
            {
                if (other != action && Get(other) == key)
                {
                    Store(other, previous);
                    swapped = other;
                }
            }

            Store(action, key);
            UserPrefs.Save();
            return swapped;
        }

        public static void Reset()
        {
            foreach (KeyAction action in AllActions)
                UserPrefs.DeleteKey(Prefix + action);
            UserPrefs.Save();
            keys = null;
            version++;
        }

        public static bool IsReserved(Key key)
        {
            return key is Key.None or Key.Escape or Key.Enter or Key.KpEnter or Key.Backspace
                or Key.Up or Key.Down or Key.Left or Key.Right
                or (>= Key.Key0 and <= Key.Key9) or (>= Key.Kp0 and <= Key.Kp9);
        }

        public static bool Down(KeyAction action)
        {
            Key key = Get(action);
            return !IsCapturing && key != Key.None && FrameInput.KeyDown(key);
        }

        public static bool Held(KeyAction action)
        {
            Key key = Get(action);
            return !IsCapturing && key != Key.None && FrameInput.KeyHeld(key);
        }

        public static bool Up(KeyAction action)
        {
            Key key = Get(action);
            return !IsCapturing && key != Key.None && FrameInput.KeyUp(key);
        }

        public static float HorizontalAxis()
        {
            return Axis(KeyAction.MoveLeft, KeyAction.MoveRight, Key.Left, Key.Right);
        }

        public static float VerticalAxis()
        {
            return Axis(KeyAction.MoveBack, KeyAction.MoveForward, Key.Down, Key.Up);
        }

        public static string Label(KeyAction action)
        {
            return KeyLabel(Get(action));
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

        private static float Axis(KeyAction negative, KeyAction positive, Key negativeArrow, Key positiveArrow)
        {
            float value = 0f;
            if (Held(negative) || FrameInput.KeyHeld(negativeArrow))
                value--;
            if (Held(positive) || FrameInput.KeyHeld(positiveArrow))
                value++;
            return value;
        }

        private static Key Default(KeyAction action)
        {
            return action switch
            {
                KeyAction.MoveForward => Key.W,
                KeyAction.MoveBack => Key.S,
                KeyAction.MoveLeft => Key.A,
                KeyAction.MoveRight => Key.D,
                KeyAction.Interact => Key.E,
                KeyAction.Flashlight => Key.T,
                KeyAction.FreeMouse => Key.Tab,
                KeyAction.EyeControl => Key.N,
                KeyAction.FastCarousel => Key.F,
                KeyAction.LevelSelect => Key.L,
                KeyAction.Hint => Key.H,
                KeyAction.RestartListening => Key.V,
                KeyAction.EyeDrivingMode => Key.G,
                KeyAction.UprightCar => Key.R,
                KeyAction.CameraPanel => Key.F1,
                KeyAction.EmotionCalibration => Key.F2,
                KeyAction.EyeTrackingCalibration => Key.F3,
                KeyAction.Microphone => Key.F4,
                _ => Key.F5,
            };
        }

        private static Key[] Load()
        {
            if (keys != null)
                return keys;

            keys = new Key[AllActions.Length];
            foreach (KeyAction action in AllActions)
            {
                Key key = (Key)UserPrefs.GetLong(Prefix + action, (long)Default(action));
                keys[(int)action] = IsReserved(key) ? Default(action) : key;
            }

            return keys;
        }

        private static void Store(KeyAction action, Key key)
        {
            Load()[(int)action] = key;
            UserPrefs.SetLong(Prefix + action, (long)key);
            version++;
        }
    }
}
