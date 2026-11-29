using Godot;

namespace GameHub.Common
{
    public static class GameAudio
    {
        private const float SilentDecibels = -80f;

        public static string Bus(AudioChannel channel)
        {
            return channel == AudioChannel.Music ? "Music" : "Effects";
        }

        public static void Route(AudioStreamPlayer player, AudioChannel channel)
        {
            player.Bus = Bus(channel);
        }

        public static void Route(AudioStreamPlayer3D player, AudioChannel channel)
        {
            player.Bus = Bus(channel);
        }

        public static void SetVolumes(float master, float music, float effects)
        {
            SetVolume("Master", master);
            SetVolume(Bus(AudioChannel.Music), music);
            SetVolume(Bus(AudioChannel.Effects), effects);
        }

        public static float Decibels(float volume)
        {
            return volume <= 0.0001f ? SilentDecibels : Mathf.Max(SilentDecibels, Mathf.LinearToDb(volume));
        }

        private static void SetVolume(string bus, float volume)
        {
            AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(bus), Decibels(volume));
        }
    }
}
