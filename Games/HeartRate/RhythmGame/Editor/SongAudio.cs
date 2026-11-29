#if TOOLS
using System;
using Godot;

namespace GameHub.RhythmGame.Editor
{
    public static class SongAudio
    {
        private const int Channels = 2;
        private const int ChunkFrames = 16384;
        private const float ClickFrequency = 1800f;
        private const float ClickSeconds = 0.04f;
        private const float ClickVolume = 0.5f;
        private const float AccentVolume = 0.9f;
        private const float MusicVolume = 0.7f;

        public static SongDetection Detect(AudioStream clip)
        {
            double length = clip.GetLength();
            int frames = (int)(length * OnsetAnalyzer.SampleRate);
            float[] samples = Samples(clip, 0d, frames);
            OnsetCore core = new(OnsetAnalyzer.SampleRate, frames);
            core.Feed(samples, frames, Channels);
            return SongDetector.Detect(core.Curves(), length);
        }

        public static AudioStreamWav PreviewWithClicks(AudioStream clip, double start, double bpm, double firstBeat, double seconds)
        {
            const int frequency = OnsetAnalyzer.SampleRate;
            int total = (int)(clip.GetLength() * frequency);
            int offset = Math.Clamp((int)(start * frequency), 0, total - 1);
            int frames = Math.Min((int)(seconds * frequency), total - offset);
            double from = (double)offset / frequency;
            float[] data = Samples(clip, from, frames);
            for (int i = 0; i < data.Length; i++)
                data[i] *= MusicVolume;

            double beat = 60d / bpm;
            long firstIndex = (long)Math.Ceiling((from - firstBeat) / beat);
            for (long index = firstIndex; firstBeat + (index * beat) < from + seconds; index++)
            {
                int at = (int)((firstBeat + (index * beat) - from) * frequency);
                AddClick(data, at, frames, frequency, index % BeatGrid.BeatsPerMeasure == 0 ? AccentVolume : ClickVolume);
            }

            return ToneFactory.ToStream(data, Channels);
        }

        private static float[] Samples(AudioStream clip, double start, int frames)
        {
            AudioStreamPlayback playback = clip.InstantiatePlayback() ?? throw new InvalidOperationException($"The audio of '{clip.ResourcePath.GetFile()}' could not be read.");
            playback.Start(start);
            float[] data = new float[frames * Channels];
            for (int read = 0; read < frames; read += ChunkFrames)
            {
                Vector2[] mixed = OnsetAnalyzer.Decode(playback, Math.Min(ChunkFrames, frames - read));
                for (int i = 0; i < mixed.Length; i++)
                {
                    data[(read + i) * Channels] = mixed[i].X;
                    data[((read + i) * Channels) + 1] = mixed[i].Y;
                }
            }

            return data;
        }

        private static void AddClick(float[] data, int start, int frames, int frequency, float volume)
        {
            int length = (int)(ClickSeconds * frequency);
            for (int i = 0; i < length && start + i < frames; i++)
            {
                if (start + i < 0)
                    continue;

                float time = i / (float)frequency;
                float value = volume * Mathf.Exp(-time * 120f) * Mathf.Sin(2f * Mathf.Pi * ClickFrequency * time);
                for (int channel = 0; channel < Channels; channel++)
                {
                    int index = ((start + i) * Channels) + channel;
                    data[index] = Mathf.Clamp(data[index] + value, -1f, 1f);
                }
            }
        }
    }
}
#endif
