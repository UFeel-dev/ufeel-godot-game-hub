using Godot;

namespace GameHub.RhythmGame
{
    public sealed class SongSamples : ISongSamples
    {
        public const int StandardRate = 44100;

        private readonly AudioStreamPlayback? playback;

        public SongSamples(AudioStream stream)
        {
            Frames = (int)(stream.GetLength() * StandardRate);
            playback = stream.InstantiatePlayback();
            playback?.Start(0d);
        }

        public int SampleRate => StandardRate;

        public int Channels => 2;

        public int Frames { get; }

        public bool IsLoaded => true;

        public string? Problem => playback == null ? "its audio could not be read" : null;

        public static Vector2[] Decode(AudioStreamPlayback playback, int frames)
        {
            return playback.MixAudio(AudioServer.GetMixRate() / StandardRate, frames);
        }

        public void Read(float[] buffer, int firstFrame, int frames)
        {
            Vector2[] mixed = Decode(playback!, frames);
            for (int i = 0; i < mixed.Length; i++)
            {
                buffer[i * Channels] = mixed[i].X;
                buffer[(i * Channels) + 1] = mixed[i].Y;
            }
        }
    }
}
