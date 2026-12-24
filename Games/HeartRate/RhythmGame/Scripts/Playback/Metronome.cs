using Godot;

namespace GameHub.RhythmGame
{
    public sealed class Metronome : IMetronome
    {
        private readonly AudioStreamPlayer source;
        private bool isStartPending;

        public Metronome(AudioStreamPlayer source)
        {
            this.source = source;
        }

        public double Now => AudioClock.Now;

        public double FirstClick { get; private set; }

        public void Play(double firstClick, double interval)
        {
            source.Stop();
            source.Stream = ToneFactory.CreateMetronome(interval);
            FirstClick = firstClick;
            isStartPending = true;
        }

        public void Silence()
        {
            isStartPending = false;
            source.Stop();
        }

        public void Tick()
        {
            if (!isStartPending || AudioClock.NextMix < FirstClick)
                return;

            isStartPending = false;
            FirstClick = AudioClock.NextMix;
            source.Play();
        }
    }
}
