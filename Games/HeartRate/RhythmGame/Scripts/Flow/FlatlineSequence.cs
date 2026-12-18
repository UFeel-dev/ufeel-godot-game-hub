using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class FlatlineSequence
    {
        private const float Duration = 2.8f;
        private const float WindDown = 1.2f;
        private const float MinPitch = 0.35f;
        private const float FlashAlpha = 0.45f;
        private const float FlashSeconds = 0.9f;

        private readonly SessionContext context;
        private float elapsed;
        private float startVolume;
        private float startPitch;
        private float level;

        public FlatlineSequence(SessionContext context)
        {
            this.context = context;
        }

        public RhythmFail? Screen { get; private set; }

        public void Begin(float currentLevel)
        {
            elapsed = 0f;
            level = currentLevel;
            startVolume = Mathf.DbToLinear(context.Music.VolumeDb);
            startPitch = context.Music.PitchScale;
            context.Sounds.Flatline();
            context.Stage.Overlay.Flash(new Rgba(UiPalette.Danger, FlashAlpha), FlashSeconds);
            Screen = new RhythmFail(context.Stage.Layers, context.Stage.Shared.Skin);
        }

        public bool Tick(float deltaTime)
        {
            elapsed += deltaTime;
            float windDown = Mathf.Clamp(elapsed / WindDown, 0f, 1f);
            context.Music.PitchScale = Mathf.Lerp(startPitch, MinPitch, windDown);
            context.Music.VolumeDb = GameAudio.Decibels(Mathf.Lerp(startVolume, 0f, windDown));
            HeartRateMonitor monitor = context.Monitor;
            context.Stage.Hud.TickHeart(deltaTime, monitor.SmoothedBpm, monitor.HasReading, 0f, level, 0f, true);
            Screen?.Tick(deltaTime);
            return elapsed >= Duration;
        }

        public void End()
        {
            context.Music.Stop();
            context.Music.PitchScale = 1f;
        }

        public void Close()
        {
            Screen?.Close();
            Screen = null;
        }
    }
}
