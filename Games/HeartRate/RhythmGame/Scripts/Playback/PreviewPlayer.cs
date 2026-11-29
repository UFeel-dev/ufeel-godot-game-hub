using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class PreviewPlayer
    {
        private const float Volume = 0.6f;
        private const float FadeOutSeconds = 0.25f;
        private const float FadeInSeconds = 0.6f;
        private const float WindowSeconds = 20f;
        private const float EndMargin = 0.5f;

        private readonly AudioStreamPlayer source;

        private RhythmSong? requested;
        private RhythmSong? suspended;
        private RhythmSong? playing;
        private float windowEnd;
        private float volume;

        public PreviewPlayer(AudioStreamPlayer source)
        {
            this.source = source;
        }

        public void Play(RhythmSong? song)
        {
            requested = song;
        }

        public void Stop()
        {
            requested = null;
        }

        public void Suspend()
        {
            suspended = requested;
            requested = null;
        }

        public void Resume()
        {
            requested = suspended;
            suspended = null;
        }

        public void Tick(float deltaTime)
        {
            if (playing != null && NeedsRestart())
            {
                volume = Mathf.MoveToward(volume, 0f, deltaTime * Volume / FadeOutSeconds);
                source.VolumeDb = GameAudio.Decibels(volume);
                if (volume > 0f)
                    return;

                source.Stop();
                playing = null;
            }

            if (playing == null && requested != null)
                TryStart(requested);

            if (playing != null)
            {
                volume = Mathf.MoveToward(volume, Volume, deltaTime * Volume / FadeInSeconds);
                source.VolumeDb = GameAudio.Decibels(volume);
            }
        }

        private bool NeedsRestart()
        {
            return playing != requested || !source.Playing || source.GetPlaybackPosition() >= windowEnd;
        }

        private void TryStart(RhythmSong song)
        {
            AudioStream? clip = song.Clip;
            if (clip == null)
                return;

            float length = (float)clip.GetLength();
            float start = Mathf.Clamp(song.PreviewStart, 0f, Mathf.Max(0f, length - WindowSeconds));
            source.Stream = clip;
            source.PitchScale = 1f;
            windowEnd = Mathf.Min(start + WindowSeconds, length - EndMargin);
            volume = 0f;
            source.VolumeDb = GameAudio.Decibels(0f);
            source.Play(start);
            playing = song;
        }
    }
}
