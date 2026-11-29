using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class UiSounds
    {
        private readonly OneShotAudio source;
        private readonly AudioStream? beep;
        private readonly AudioStream flatline;

        public UiSounds(OneShotAudio source, AudioStream? beep, AudioStream flatline)
        {
            this.source = source;
            this.beep = beep;
            this.flatline = flatline;
        }

        public void Move()
        {
            PlayBeep(1.8f, 0.05f);
        }

        public void Confirm()
        {
            PlayBeep(1.3f, 0.12f);
        }

        public void Back()
        {
            PlayBeep(0.9f, 0.08f);
        }

        public void Flatline()
        {
            source.Play(flatline, 0.6f);
        }

        private void PlayBeep(float pitch, float volume)
        {
            if (beep != null)
                source.Play(beep, volume, pitch);
        }
    }
}
