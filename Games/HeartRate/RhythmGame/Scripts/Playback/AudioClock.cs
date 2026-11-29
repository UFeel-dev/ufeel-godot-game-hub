using Godot;

namespace GameHub.RhythmGame
{
    public static class AudioClock
    {
        public static double Now => Time.GetTicksUsec() / 1_000_000d;

        public static double NextMix => Now + AudioServer.GetTimeToNextMix();
    }
}
