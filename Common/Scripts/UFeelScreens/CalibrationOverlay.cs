using Godot;

namespace GameHub.Common
{
    public sealed class CalibrationOverlay
    {
        private readonly Control root;

        private double pausedTimeScale = 1d;

        public CalibrationOverlay(Control root)
        {
            this.root = root;
            root.Visible = false;
        }

        public bool IsShown { get; private set; }

        public void SetShown(bool shown)
        {
            if (shown == IsShown)
                return;

            IsShown = shown;
            root.Visible = shown;
            if (shown)
            {
                pausedTimeScale = Engine.TimeScale;
                Engine.TimeScale = 0d;
                UiFocus.Capture(this);
            }
            else
            {
                Engine.TimeScale = pausedTimeScale;
                UiFocus.Release(this);
            }
        }
    }
}
