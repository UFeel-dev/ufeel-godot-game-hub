using Godot;

namespace GameHub.Common
{
    public sealed class ChargeSound
    {
        private const float Volume = 0.45f;
        private const float MinPitch = 0.8f;
        private const float PitchRange = 0.6f;
        private const float Fade = 4f;

        private float target;
        private float volume;

        public ChargeSound(AudioStreamPlayer source)
        {
            Source = source;
            source.Stream = GameSounds.Clip(SoundCue.Charge);
            source.VolumeDb = GameAudio.Decibels(0f);
        }

        public AudioStreamPlayer Source { get; }

        public void Set(float progress)
        {
            Source.PitchScale = MinPitch + (progress * PitchRange);
            target = progress > 0f ? Volume * (0.3f + (0.7f * progress)) : 0f;
            if (target > 0f && !Source.Playing)
                Source.Play();
        }

        public void Stop()
        {
            target = 0f;
        }

        public void Tick(float deltaTime)
        {
            volume = Mathf.MoveToward(volume, target, Fade * deltaTime);
            Source.VolumeDb = GameAudio.Decibels(volume);
            if (volume <= 0f && Source.Playing)
                Source.Stop();
        }
    }
}
