using System;
using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class MusicPlayer : ISongAudio
    {
        private readonly AudioStreamPlayer source;
        private readonly IReadOnlyDictionary<SongInfo, AudioStream> streams;
        private bool isStartPending;
        private double startTime;
        private double startPosition;

        public MusicPlayer(AudioStreamPlayer source, IReadOnlyDictionary<SongInfo, AudioStream> streams)
        {
            this.source = source;
            this.streams = streams;
        }

        public double Now => AudioClock.Now;

        public double? Position => source.Playing ? source.GetPlaybackPosition() : null;

        public void Load(SongInfo song) => source.Stream = streams[song];

        public void PlayAt(double time, double position)
        {
            startTime = time;
            startPosition = position;
            isStartPending = true;
        }

        public void SetPitch(float pitch) => source.PitchScale = pitch;

        public void SetVolume(float volume) => source.VolumeDb = GameAudio.Decibels(volume);

        public void Silence()
        {
            isStartPending = false;
            source.Stop();
        }

        public void Tick()
        {
            if (!isStartPending || AudioClock.Now < startTime)
                return;

            isStartPending = false;
            double from = Math.Max(0d, startPosition + ((AudioClock.NextMix - startTime) * source.PitchScale));
            if (from < source.Stream.GetLength())
                source.Play((float)from);
        }
    }
}
