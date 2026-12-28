using System.Collections.Generic;
using System.Text;
using Godot;

namespace GameHub.Common
{
    public sealed partial class FrameInput : Node
    {
        private const float MouseSwitchDistance = 8f;

        private static readonly HashSet<Key> Pressed = new();
        private static readonly HashSet<Key> Released = new();
        private static readonly HashSet<Key> Labels = new();
        private static readonly HashSet<Key> PendingPressed = new();
        private static readonly HashSet<Key> PendingReleased = new();
        private static readonly HashSet<Key> PendingLabels = new();

        private static readonly StringBuilder PendingText = new();

        private static Key pendingFirstKey = Key.None;
        private static Vector2 pendingMotion;
        private static float pendingScroll;
        private static bool pendingClick;

        public static Vector2 MouseDelta { get; private set; }

        public static Vector2 MousePosition { get; private set; }

        public static Vector2 ViewSize { get; private set; }

        public static float Scroll { get; private set; }

        public static bool MousePressed { get; private set; }

        public static Key FirstKeyDown { get; private set; } = Key.None;

        public static string TypedText { get; private set; } = string.Empty;

        public static bool KeyDown(Key key) => Pressed.Contains(key);

        public static bool KeyUp(Key key) => Released.Contains(key);

        public static bool KeyHeld(Key key) => Input.IsPhysicalKeyPressed(key);

        public static bool LabelDown(Key key) => Labels.Contains(key);

        public override void _EnterTree()
        {
            ProcessMode = ProcessModeEnum.Always;
            ProcessPriority = int.MinValue;
            Input.Singleton.JoyConnectionChanged += OnJoyConnectionChanged;
            PadInput.RefreshDevices();
        }

        public override void _ExitTree()
        {
            Input.Singleton.JoyConnectionChanged -= OnJoyConnectionChanged;
        }

        public override void _Input(InputEvent inputEvent)
        {
            if (AutomatedRun.IsOn && inputEvent is InputEventMouse)
                return;

            if (inputEvent is InputEventKey { Pressed: true } typed)
                AddText(typed);

            switch (inputEvent)
            {
                case InputEventKey { Echo: false } key:
                    Key physical = key.PhysicalKeycode != Key.None ? key.PhysicalKeycode : key.Keycode;
                    if (key.Pressed)
                    {
                        PadInput.SetActive(false);
                        PendingPressed.Add(physical);
                        PendingLabels.Add(key.Keycode);
                        if (pendingFirstKey == Key.None)
                            pendingFirstKey = physical;
                    }
                    else
                    {
                        PendingReleased.Add(physical);
                    }

                    break;
                case InputEventMouseMotion motion:
                    pendingMotion += motion.ScreenRelative;
                    break;
                case InputEventMouseButton { Pressed: true } button:
                    PadInput.SetActive(false);
                    if (button.ButtonIndex == MouseButton.Left)
                        pendingClick = true;
                    else if (button.ButtonIndex == MouseButton.WheelUp)
                        pendingScroll++;
                    else if (button.ButtonIndex == MouseButton.WheelDown)
                        pendingScroll--;
                    break;
            }
        }

        public override void _Notification(int what)
        {
            if (what == NotificationApplicationFocusIn)
                KeyLayout.Invalidate();
        }

        public override void _Process(double delta)
        {
            Swap(Pressed, PendingPressed);
            Swap(Released, PendingReleased);
            Swap(Labels, PendingLabels);
            FirstKeyDown = pendingFirstKey;
            TypedText = PendingText.ToString();
            PendingText.Clear();
            MouseDelta = pendingMotion;
            if (pendingMotion.LengthSquared() > MouseSwitchDistance * MouseSwitchDistance)
                PadInput.SetActive(false);

            Scroll = pendingScroll;
            MousePressed = pendingClick;
            MousePosition = AutomatedRun.IsOn ? Vector2.Zero : GetViewport().GetMousePosition();
            ViewSize = GetViewport().GetVisibleRect().Size;
            pendingFirstKey = Key.None;
            pendingMotion = Vector2.Zero;
            pendingScroll = 0f;
            pendingClick = false;
            PadInput.Poll();
        }

        private static void AddText(InputEventKey key)
        {
            if (key.Keycode == Key.Backspace)
                PendingText.Append('\b');
            else if (key.Unicode is > 0 and <= char.MaxValue)
                PendingText.Append((char)key.Unicode);
        }

        private static void OnJoyConnectionChanged(long device, bool connected)
        {
            PadInput.RefreshDevices();
        }

        private static void Swap(HashSet<Key> current, HashSet<Key> pending)
        {
            current.Clear();
            current.UnionWith(pending);
            pending.Clear();
        }
    }
}
