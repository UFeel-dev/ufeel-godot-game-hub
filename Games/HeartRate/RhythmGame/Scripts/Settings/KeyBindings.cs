using System.Globalization;
using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public static class KeyBindings
    {
        public const int SlotCount = RhythmKeys.SlotCount;

        private const string Prefix = "GameHub.RhythmGame.Key.";

        private static readonly Key[] Defaults =
        {
            Key.D, Key.F, Key.J, Key.K,
            Key.Left, Key.Down, Key.Up, Key.Right,
        };

        public static Key Get(int lane, int slot)
        {
            return (Key)UserPrefs.GetLong(Name(lane, slot), (long)Defaults[(slot * LaneMask.LaneCount) + lane]);
        }

        public static void Set(int lane, int slot, Key key)
        {
            for (int otherSlot = 0; otherSlot < SlotCount; otherSlot++)
            {
                for (int otherLane = 0; otherLane < LaneMask.LaneCount; otherLane++)
                {
                    if ((otherLane != lane || otherSlot != slot) && key != Key.None && Get(otherLane, otherSlot) == key)
                        UserPrefs.SetLong(Name(otherLane, otherSlot), (long)Key.None);
                }
            }
            UserPrefs.SetLong(Name(lane, slot), (long)key);
            UserPrefs.Save();
        }

        public static void Reset()
        {
            for (int slot = 0; slot < SlotCount; slot++)
            {
                for (int lane = 0; lane < LaneMask.LaneCount; lane++)
                    UserPrefs.DeleteKey(Name(lane, slot));
            }
            UserPrefs.Save();
        }

        public static string[] PrimaryLabels()
        {
            string[] labels = new string[LaneMask.LaneCount];
            for (int lane = 0; lane < LaneMask.LaneCount; lane++)
                labels[lane] = Label(Get(lane, 0));
            return labels;
        }

        public static string[] LaneLabels()
        {
            if (!PadInput.IsActive)
                return PrimaryLabels();

            string[] labels = new string[LaneMask.LaneCount];
            for (int lane = 0; lane < LaneMask.LaneCount; lane++)
            {
                PadButton button = PadBindings.Lane(lane, PadInput.Style);
                labels[lane] = button switch
                {
                    PadButton.Left => "Left",
                    PadButton.Right => "Right",
                    _ => PadInput.Label(button),
                };
            }

            return labels;
        }

        public static string Label(Key key)
        {
            switch (key)
            {
                case Key.None:
                    return string.Empty;
                case Key.Left:
                    return "Left";
                case Key.Right:
                    return "Right";
                case Key.Up:
                    return "Up";
                case Key.Down:
                    return "Down";
            }

            return KeyLayout.Character(key).ToUpperInvariant();
        }

        private static string Name(int lane, int slot)
        {
            return Prefix + slot.ToString(CultureInfo.InvariantCulture) + "." + lane.ToString(CultureInfo.InvariantCulture);
        }
    }
}
