using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public sealed class HubAudio
    {
        private const float HumVolume = 0.28f;
        private const float HumFade = 2f;

        private readonly AudioStreamPlayer hum;
        private float volume;

        public HubAudio(Node owner, HubSoundSet sounds)
        {
            Node root = new() { Name = "HubAudio" };
            owner.AddChild(root);

            hum = new AudioStreamPlayer { Name = "CarouselHum", Stream = sounds.CarouselHum, VolumeDb = GameAudio.Decibels(0f), Autoplay = true };
            GameAudio.Route(hum, AudioChannel.Effects);
            root.AddChild(hum);
        }

        public void Stop()
        {
            hum.Stop();
        }

        public void Tick(float deltaTime, bool hubActive, bool carouselTurning)
        {
            volume = Mathf.MoveToward(volume, hubActive && carouselTurning ? HumVolume : 0f, HumFade * deltaTime);
            hum.VolumeDb = GameAudio.Decibels(volume);
        }
    }
}
