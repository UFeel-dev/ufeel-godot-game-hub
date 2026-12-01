using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    public static class UiFocus
    {
        private static readonly List<object> Owners = new();
        private static ulong changedFrame = ulong.MaxValue;

        public static bool IsFree => Owners.Count == 0 && Engine.GetProcessFrames() != changedFrame;

        public static bool IsCaptured => Owners.Count > 0;

        public static void Capture(object owner)
        {
            if (Owners.Contains(owner))
                return;
            Owners.Add(owner);
            changedFrame = Engine.GetProcessFrames();
        }

        public static void Release(object owner)
        {
            if (Owners.Remove(owner))
                changedFrame = Engine.GetProcessFrames();
        }

        public static void KeepOnTop(object owner)
        {
            if (IsTop(owner))
                return;

            Owners.Remove(owner);
            Capture(owner);
        }

        public static bool IsTop(object owner)
        {
            return Owners.Count > 0 && Owners[^1] == owner;
        }

        public static bool Has(object owner)
        {
            return IsTop(owner) && Engine.GetProcessFrames() != changedFrame;
        }
    }
}
