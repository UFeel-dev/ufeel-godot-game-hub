using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class LaneKeys : ILaneKeys
    {
        private static readonly Key[] Defaults =
        {
            Key.D, Key.F, Key.J, Key.K,
            Key.Left, Key.Down, Key.Up, Key.Right,
        };

        public int PressedKey => (int)FrameInput.FirstKeyDown;

        public int DefaultKey(int lane, int slot) => (int)Defaults[(slot * LaneMask.LaneCount) + lane];

        public string Label(int key) => (Key)key switch
        {
            Key.Left => "Left",
            Key.Right => "Right",
            Key.Up => "Up",
            Key.Down => "Down",
            Key other => KeyLayout.Character(other).ToUpperInvariant(),
        };

        public bool Down(int key) => FrameInput.KeyDown((Key)key);

        public bool Held(int key) => FrameInput.KeyHeld((Key)key);

        public bool Down(PadButton button) => PadInput.Down(button);

        public bool Held(PadButton button) => PadInput.Held(button);
    }
}
