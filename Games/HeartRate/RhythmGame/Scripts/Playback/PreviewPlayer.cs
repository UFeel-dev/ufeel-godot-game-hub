using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class PreviewPlayer : IPreviewAudio
    {
        private readonly AudioStreamPlayer source;
        private readonly IReadOnlyDictionary<SongInfo, AudioStream> streams;

        public PreviewPlayer(AudioStreamPlayer source, IReadOnlyDictionary<SongInfo, AudioStream> streams)
        {
            this.source = source;
            this.streams = streams;
        }

        public bool IsPlaying => source.Playing;

        public double Position => source.GetPlaybackPosition();

        public bool TryPlay(SongInfo song, float position)
        {
            source.Stream = streams[song];
            source.Play(position);
            return true;
        }

        public void SetVolume(float volume) => source.VolumeDb = GameAudio.Decibels(volume);

        public void Silence() => source.Stop();
    }
}
