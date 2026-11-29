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

        public ChargeSound(Node source)
        {
            Source = source;
            if (GameSounds.Clip(SoundCue.Charge) is AudioStream clip)
                source.Set(AudioStreamPlayer.PropertyName.Stream, clip);
            Apply();
        }

        public Node Source { get; }

        private bool IsPlaying => Source.Get(AudioStreamPlayer.PropertyName.Playing).AsBool();

        public void Set(float progress)
        {
            Source.Set(AudioStreamPlayer.PropertyName.PitchScale, MinPitch + (progress * PitchRange));
            target = progress > 0f ? Volume * (0.3f + (0.7f * progress)) : 0f;
            if (target > 0f && !IsPlaying)
                Source.Call(AudioStreamPlayer.MethodName.Play);
        }

        public void Stop()
        {
            target = 0f;
        }

        public void Tick(float deltaTime)
        {
            volume = Mathf.MoveToward(volume, target, Fade * deltaTime);
            Apply();
            if (volume <= 0f && IsPlaying)
                Source.Call(AudioStreamPlayer.MethodName.Stop);
        }

        private void Apply()
        {
            Source.Set(AudioStreamPlayer.PropertyName.VolumeDb, GameAudio.Decibels(volume));
        }
    }
}
