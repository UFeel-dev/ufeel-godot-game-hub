using System;
using System.Collections.Generic;
using GameHub.Platform;

namespace GameHub.Common
{
    public static class GamePause
    {
        private static readonly List<Action> FocusLostHandlers = new();
        private static long heldFrame = -2;

        private static bool IsHeld => HubServices.Clock.Frame - heldFrame <= 1;

        // Call it every frame a game shows its own menu.
        public static void Hold() => heldFrame = HubServices.Clock.Frame;

        public static void UseCustomPause(Action onFocusLost)
        {
            FocusLostHandlers.Add(onFocusLost);
        }

        public static void ReleaseCustomPause(Action onFocusLost)
        {
            FocusLostHandlers.Remove(onFocusLost);
        }

        public static bool HandleFocusLost()
        {
            if (AutomatedRun.IsOn || IsHeld)
                return true;

            if (FocusLostHandlers.Count == 0)
                return false;

            FocusLostHandlers[FocusLostHandlers.Count - 1]();
            return true;
        }
    }
}
