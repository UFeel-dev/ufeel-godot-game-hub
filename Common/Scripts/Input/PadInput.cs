using System;
using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    /// <summary>Gamepad state for the current frame, polled by <see cref="FrameInput"/> and merged across connected pads.</summary>
    public static class PadInput
    {
        private const float StickDeadZone = 0.2f;
        private const float DirectionThreshold = 0.5f;
        private const float TriggerThreshold = 0.5f;

        private static readonly PadButton[] Buttons = Enum.GetValues<PadButton>();
        private static readonly bool[] Current = new bool[Buttons.Length];
        private static readonly bool[] Previous = new bool[Buttons.Length];
        private static readonly List<(int Device, PadStyle Style)> Devices = new();

        public static bool IsConnected => Devices.Count > 0;

        /// <summary>Gets whether the last input came from a gamepad rather than the keyboard or mouse.</summary>
        public static bool IsActive { get; private set; }

        /// <summary>Gets a number that changes each time <see cref="IsActive"/> does, so labels know to refresh.</summary>
        public static int ActiveVersion { get; private set; }

        public static event Action? ActiveChanged;

        public static PadStyle Style { get; private set; }

        /// <summary>Gets the movement, from the D-pad when pressed or else the left stick, with up as positive Y.</summary>
        public static Vector2 Move { get; private set; }

        /// <summary>Gets the right stick, with up as positive Y.</summary>
        public static Vector2 Look { get; private set; }

        public static float LeftTrigger { get; private set; }

        public static float RightTrigger { get; private set; }

        public static bool Down(PadButton button) => Current[(int)button] && !Previous[(int)button];

        public static bool Held(PadButton button) => Current[(int)button];

        public static bool Up(PadButton button) => !Current[(int)button] && Previous[(int)button];

        public static string Label(PadButton button) => PadBindings.Label(button, Style);

        internal static void RefreshDevices()
        {
            Devices.Clear();
            foreach (int device in Input.GetConnectedJoypads())
                Devices.Add((device, StyleOf(device)));

            if (Devices.Count > 0)
                Style = Devices[0].Style;
            else
                SetActive(false);
        }

        internal static void SetActive(bool active)
        {
            if (IsActive == active)
                return;

            IsActive = active;
            ActiveVersion++;
            ActiveChanged?.Invoke();
        }

        internal static void Poll()
        {
            Array.Copy(Current, Previous, Current.Length);
            Array.Clear(Current);
            Vector2 leftStick = Vector2.Zero;
            Vector2 rightStick = Vector2.Zero;
            LeftTrigger = 0f;
            RightTrigger = 0f;
            foreach ((int device, PadStyle style) in Devices)
            {
                bool used = PollButtons(device, style == PadStyle.Nintendo);
                Vector2 left = Stick(device, JoyAxis.LeftX, JoyAxis.LeftY);
                Vector2 right = Stick(device, JoyAxis.RightX, JoyAxis.RightY);
                float leftTrigger = Input.GetJoyAxis(device, JoyAxis.TriggerLeft);
                float rightTrigger = Input.GetJoyAxis(device, JoyAxis.TriggerRight);
                if (left.LengthSquared() > leftStick.LengthSquared())
                    leftStick = left;
                if (right.LengthSquared() > rightStick.LengthSquared())
                    rightStick = right;
                LeftTrigger = Mathf.Max(LeftTrigger, leftTrigger);
                RightTrigger = Mathf.Max(RightTrigger, rightTrigger);
                if (used || left != Vector2.Zero || right != Vector2.Zero || leftTrigger > TriggerThreshold || rightTrigger > TriggerThreshold)
                {
                    Style = style;
                    SetActive(true);
                }
            }

            Merge(PadButton.LeftTrigger, LeftTrigger > TriggerThreshold);
            Merge(PadButton.RightTrigger, RightTrigger > TriggerThreshold);
            Vector2 dpad = new(
                (Current[(int)PadButton.Right] ? 1f : 0f) - (Current[(int)PadButton.Left] ? 1f : 0f),
                (Current[(int)PadButton.Up] ? 1f : 0f) - (Current[(int)PadButton.Down] ? 1f : 0f));
            Move = dpad != Vector2.Zero ? dpad.Normalized() : leftStick;
            Look = rightStick;
            Merge(PadButton.Up, leftStick.Y > DirectionThreshold);
            Merge(PadButton.Down, leftStick.Y < -DirectionThreshold);
            Merge(PadButton.Left, leftStick.X < -DirectionThreshold);
            Merge(PadButton.Right, leftStick.X > DirectionThreshold);
        }

        private static bool PollButtons(int device, bool nintendo)
        {
            bool used = false;
            foreach (PadButton button in Buttons)
            {
                if (JoyButtonOf(button, nintendo) is not JoyButton joyButton || !Input.IsJoyButtonPressed(device, joyButton))
                    continue;

                Current[(int)button] = true;
                used = true;
            }

            return used;
        }

        private static void Merge(PadButton button, bool pressed)
        {
            Current[(int)button] |= pressed;
        }

        /// <summary>Gets the button at the label's place. SDL names buttons by position, so A is at the bottom.</summary>
        private static JoyButton? JoyButtonOf(PadButton button, bool nintendo)
        {
            return button switch
            {
                PadButton.A => nintendo ? JoyButton.B : JoyButton.A,
                PadButton.B => nintendo ? JoyButton.A : JoyButton.B,
                PadButton.X => nintendo ? JoyButton.Y : JoyButton.X,
                PadButton.Y => nintendo ? JoyButton.X : JoyButton.Y,
                PadButton.LeftShoulder => JoyButton.LeftShoulder,
                PadButton.RightShoulder => JoyButton.RightShoulder,
                PadButton.Select => JoyButton.Back,
                PadButton.Start => JoyButton.Start,
                PadButton.Up => JoyButton.DpadUp,
                PadButton.Down => JoyButton.DpadDown,
                PadButton.Left => JoyButton.DpadLeft,
                PadButton.Right => JoyButton.DpadRight,
                _ => null,
            };
        }

        private static Vector2 Stick(int device, JoyAxis xAxis, JoyAxis yAxis)
        {
            Vector2 raw = new(Input.GetJoyAxis(device, xAxis), -Input.GetJoyAxis(device, yAxis));
            float length = raw.Length();
            if (length < StickDeadZone)
                return Vector2.Zero;

            return raw / length * Mathf.Min(1f, (length - StickDeadZone) / (1f - StickDeadZone));
        }

        private static PadStyle StyleOf(int device)
        {
            string name = Input.GetJoyName(device);
            return name.Contains("Nintendo", StringComparison.OrdinalIgnoreCase) || name.Contains("Switch", StringComparison.OrdinalIgnoreCase)
                ? PadStyle.Nintendo
                : PadStyle.Xbox;
        }
    }
}
