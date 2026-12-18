using System;
using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public static class SettingsHotkeys
    {
        public static bool Handle(RhythmOverlay overlay)
        {
            if (FrameInput.KeyDown(Key.Pagedown))
                return Scroll(overlay, 1);
            if (FrameInput.KeyDown(Key.Pageup))
                return Scroll(overlay, -1);
            if (FrameInput.KeyDown(Key.Minus) || FrameInput.KeyDown(Key.KpSubtract))
                return Offset(overlay, -1);
            return (FrameInput.KeyDown(Key.Equal) || FrameInput.KeyDown(Key.KpAdd)) && Offset(overlay, 1);
        }

        private static bool Scroll(RhythmOverlay overlay, int steps)
        {
            int value = RhythmSettings.AdjustScroll(steps, MenuKeys.Fine());
            overlay.Toast(FormattableString.Invariant($"Scroll speed   {value} ms on screen"));
            return true;
        }

        private static bool Offset(RhythmOverlay overlay, int steps)
        {
            int value = RhythmSettings.AdjustOffset(steps, MenuKeys.Fine());
            overlay.Toast(FormattableString.Invariant($"Audio offset   {value:+0;-0;0} ms"));
            return true;
        }
    }
}
