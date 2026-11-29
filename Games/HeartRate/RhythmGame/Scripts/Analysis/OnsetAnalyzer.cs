using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class OnsetAnalyzer
    {
        public const int SampleRate = 44100;

        private const int Channels = 2;
        private const int ChunkFrames = 16384;
        private const float ReadShare = 0.9f;

        private readonly AudioStreamPlayback? playback;
        private readonly float[] buffer = new float[ChunkFrames * Channels];
        private readonly OnsetCore core;
        private readonly double length;
        private readonly int totalFrames;

        private int readFrames;
        private Task<ChartSet>? finishing;

        public OnsetAnalyzer(RhythmSong song)
        {
            Song = song;
            length = song.Clip?.GetLength() ?? 0d;
            totalFrames = (int)(length * SampleRate);
            core = new OnsetCore(SampleRate, totalFrames);
            playback = song.Clip?.InstantiatePlayback();
            if (playback == null || totalFrames <= 0)
            {
                Fail($"Rhythm song '{Song.Id}' audio could not be read.");
                return;
            }

            playback.Start(0d);
        }

        public RhythmSong Song { get; }

        public ChartSet? Result { get; private set; }

        public bool Failed { get; private set; }

        public float Progress => Result != null ? 1f : ReadShare * readFrames / Math.Max(1, totalFrames);

        private bool IsDone => Result != null || Failed;

        public static Vector2[] Decode(AudioStreamPlayback playback, int frames)
        {
            return playback.MixAudio(AudioServer.GetMixRate() / SampleRate, frames);
        }

        public void Step(double budgetMilliseconds)
        {
            if (IsDone || playback == null)
                return;
            if (finishing != null)
            {
                Collect(finishing);
                return;
            }

            Stopwatch watch = Stopwatch.StartNew();
            while (readFrames < totalFrames && watch.Elapsed.TotalMilliseconds < budgetMilliseconds)
                ReadChunk(playback);

            if (readFrames >= totalFrames)
                StartFinish();
        }

        private static int StableSeed(string text)
        {
            unchecked
            {
                int hash = (int)2166136261;
                foreach (char character in text)
                    hash = (hash ^ character) * 16777619;
                return hash & int.MaxValue;
            }
        }

        private void ReadChunk(AudioStreamPlayback source)
        {
            int frames = Math.Min(ChunkFrames, totalFrames - readFrames);
            Vector2[] mixed = Decode(source, frames);
            for (int i = 0; i < mixed.Length; i++)
            {
                buffer[i * Channels] = mixed[i].X;
                buffer[(i * Channels) + 1] = mixed[i].Y;
            }

            core.Feed(buffer, frames, Channels);
            readFrames += frames;
        }

        private void StartFinish()
        {
            OnsetCore finishingCore = core;
            GridFit hint = new(Song.Bpm, Song.FirstBeatOffset);
            double songLength = length;
            int seed = StableSeed(Song.Id);
            finishing = Task.Run(() => ChartSetBuilder.Build(finishingCore.Finish(hint, songLength), PatternCatalogue.CreateDefault(), seed));
        }

        private void Collect(Task<ChartSet> task)
        {
            if (!task.IsCompleted)
                return;

            finishing = null;
            if (task.IsFaulted || task.IsCanceled)
            {
                if (task.Exception != null)
                    GD.PushError(task.Exception.ToString());
                Fail($"Rhythm song '{Song.Id}' analysis failed.");
                return;
            }
            Result = task.Result;
        }

        private void Fail(string message)
        {
            if (!Failed)
                GD.PushError(message);
            Failed = true;
        }
    }
}
