using System;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class SongConductor
    {
        private const double ResyncThreshold = 0.1;

        private readonly AudioStreamPlayer source;

        private double anchorClock;
        private double anchorSong;
        private double smoothed;
        private double lastPosition = -1d;
        private bool isStartPending;
        private double startClock;

        public SongConductor(AudioStreamPlayer source)
        {
            this.source = source;
        }

        public double OffsetSeconds { get; set; }

        public double SongTime => smoothed - (OffsetSeconds * Rate);

        public bool IsPaused { get; private set; }

        public float Rate { get; private set; } = 1f;

        public void Begin(AudioStream? clip, double leadIn, float rate)
        {
            source.Stop();
            source.Stream = clip;
            IsPaused = false;
            Rate = rate;
            source.PitchScale = rate;
            smoothed = -leadIn * rate;
            Schedule(smoothed, 0d);
        }

        public void Tick()
        {
            if (IsPaused)
                return;

            if (isStartPending && AudioClock.Now >= startClock)
                StartPlayback();

            smoothed = Math.Max(smoothed, Position());
            Resync();
        }

        public void SetRate(float rate)
        {
            if (IsPaused || smoothed < 0d || rate == Rate)
                return;

            anchorSong = Position();
            anchorClock = AudioClock.Now;
            Rate = rate;
            source.PitchScale = rate;
        }

        public void Pause()
        {
            if (IsPaused)
                return;

            IsPaused = true;
            isStartPending = false;
            source.Stop();
        }

        public void Resume(double delay)
        {
            if (!IsPaused)
                return;

            IsPaused = false;
            Schedule(smoothed, delay);
        }

        public void Stop()
        {
            source.Stop();
            isStartPending = false;
            IsPaused = false;
            Rate = 1f;
            source.PitchScale = 1f;
        }

        private double Position()
        {
            return anchorSong + ((AudioClock.Now - anchorClock) * Rate);
        }

        private void Resync()
        {
            if (source.Stream == null || !source.Playing || smoothed <= 0d)
                return;

            double audio = source.GetPlaybackPosition();
            if (audio == lastPosition)
                return;

            lastPosition = audio;
            if (Math.Abs(audio - Position()) <= ResyncThreshold)
                return;

            anchorSong = audio;
            anchorClock = AudioClock.Now;
        }

        private void Schedule(double songTime, double delay)
        {
            double start = AudioClock.Now + delay;
            lastPosition = -1d;
            if (songTime > 0d && source.Stream != null)
            {
                anchorSong = songTime;
                anchorClock = start;
            }
            else
            {
                anchorSong = 0d;
                anchorClock = start - (songTime / Rate);
            }

            startClock = Math.Max(start, anchorClock);
            isStartPending = source.Stream != null;
        }

        private void StartPlayback()
        {
            isStartPending = false;
            double from = Math.Max(0d, anchorSong + ((AudioClock.NextMix - anchorClock) * Rate));
            if (from < source.Stream.GetLength())
                source.Play((float)from);
        }
    }
}
