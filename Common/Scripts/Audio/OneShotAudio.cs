using Godot;

namespace GameHub.Common
{
    public sealed class OneShotAudio
    {
        private const int Voices = 16;

        private readonly AudioStreamPlayer? player;
        private readonly AudioStreamPlayer3D? spatialPlayer;

        private OneShotAudio(AudioStreamPlayer? player, AudioStreamPlayer3D? spatialPlayer)
        {
            this.player = player;
            this.spatialPlayer = spatialPlayer;
        }

        public static OneShotAudio Create(Node parent, AudioChannel channel)
        {
            AudioStreamPlayer player = new() { Name = "OneShots", Stream = new AudioStreamPolyphonic { Polyphony = Voices } };
            GameAudio.Route(player, channel);
            parent.AddChild(player);
            return new OneShotAudio(player, null);
        }

        public static OneShotAudio CreateSpatial(AudioStreamPlayer3D player)
        {
            player.Stream = new AudioStreamPolyphonic { Polyphony = Voices };
            return new OneShotAudio(null, player);
        }

        public void Play(AudioStream? clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null)
                return;

            Playback()?.PlayStream(clip, 0f, GameAudio.Decibels(volume), pitch);
        }

        public void Stop()
        {
            player?.Stop();
            spatialPlayer?.Stop();
        }

        private AudioStreamPlaybackPolyphonic? Playback()
        {
            if (player != null)
            {
                if (!player.IsInsideTree())
                    return null;
                if (!player.Playing)
                    player.Play();
                return player.GetStreamPlayback() as AudioStreamPlaybackPolyphonic;
            }

            if (spatialPlayer == null || !spatialPlayer.IsInsideTree())
                return null;
            if (!spatialPlayer.Playing)
                spatialPlayer.Play();
            return spatialPlayer.GetStreamPlayback() as AudioStreamPlaybackPolyphonic;
        }
    }
}
