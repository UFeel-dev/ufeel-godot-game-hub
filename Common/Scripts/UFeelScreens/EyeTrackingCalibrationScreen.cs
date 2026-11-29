using System;
using Godot;
using UFeel;

namespace GameHub.Common
{
    public sealed class EyeTrackingCalibrationScreen : IEyeTrackingCalibrationPresenter
    {
        private const float ScrimOpacity = 0.94f;
        private const float RingSize = 64f;
        private const float DiscSize = 40f;
        private const float CoreSize = 10f;
        private const float PulseSpeed = 4f;
        private const string HintText = "Eye tracking is not calibrated: press [b]F8[/b]";
        private const string Unavailable = "UFeel is unavailable";
        private const string Failed = "Eye-tracking calibration failed, see the console";

        private static readonly KeyHint[] Hints = { new("Cancel", 0, "Esc") };

        private readonly CalibrationOverlay overlay;
        private readonly Control target;
        private readonly TextureRect ring;
        private readonly Label instruction;
        private readonly Label status;
        private readonly CalibrationToast toast;

        private Vector2 targetPosition = new(0.5f, 0.5f);
        private string instructionText = string.Empty;
        private string statusText = string.Empty;
        private bool visible;
        private float time;

        public EyeTrackingCalibrationScreen(UiKit kit, Node parent, CalibrationToast toast)
        {
            this.toast = toast;
            Control root = UiKit.NewRect("EyeTrackingCalibration", parent);
            UiLayout.Stretch(root);

            TextureRect scrim = kit.NewSolid("Scrim", root, UiTheme.Fade(UiTheme.Backdrop, ScrimOpacity));
            UiLayout.Stretch(scrim);

            Vector2 center = new(0.5f, 0.5f);
            Label title = kit.NewText("Title", root, UiTheme.Title, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(title, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -UiTheme.Margin), new Vector2(1200f, 60f));
            title.Text = "Eye-tracking calibration";

            instruction = kit.NewText("Instruction", root, UiTheme.Body, false, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(instruction, center, new Vector2(0f, -110f), new Vector2(1400f, 40f));
            status = kit.NewText("Status", root, UiTheme.Small, false, TextAlign.Center, UiTheme.TextDim);
            UiLayout.Place(status, center, new Vector2(0f, -156f), new Vector2(1400f, 32f));

            target = UiKit.NewRect("Target", root);
            UiLayout.SetSize(target, Vector2.One * RingSize);
            ring = UiKit.NewImage("Ring", target, kit.Sprites.Ring, UiTheme.Accent);
            UiLayout.Stretch(ring);
            TextureRect disc = UiKit.NewImage("Disc", target, kit.Sprites.Circle, UiTheme.Fade(UiTheme.Accent, 0.3f));
            UiLayout.Place(disc, center, Vector2.Zero, Vector2.One * DiscSize);
            TextureRect core = UiKit.NewImage("Core", target, kit.Sprites.Circle, UiTheme.Text);
            UiLayout.Place(core, center, Vector2.Zero, Vector2.One * CoreSize);

            KeyBar keys = new(kit, root);
            keys.Set(Hints);

            overlay = new CalibrationOverlay(root);
        }

        public string? Hint =>
            !overlay.IsShown && UFeelAPI.IsAvailable && !UFeelAPI.EyeTracking.IsCalibrated && UFeelAPI.EyeTracking.IsInUse
                ? HintText
                : null;

        void IEyeTrackingCalibrationPresenter.Show() => visible = true;

        void IEyeTrackingCalibrationPresenter.Hide() => visible = false;

        void IEyeTrackingCalibrationPresenter.ShowTarget(float x, float y) => targetPosition = new Vector2(x, y);

        void IEyeTrackingCalibrationPresenter.ShowInstruction(string text) => instructionText = text;

        void IEyeTrackingCalibrationPresenter.ShowStatus(string text) => statusText = text;

        public async void Begin()
        {
            if (UFeelAPI.EyeTracking.IsCalibrating)
                return;

            if (!UFeelAPI.IsAvailable)
            {
                toast.ShowMessage(Unavailable);
                return;
            }

            try
            {
                EyeTrackingCalibrationResult outcome = await UFeelAPI.EyeTracking.CalibrateAsync(this);
                toast.ShowMessage(outcome.Succeeded || outcome.Cancelled
                    ? outcome.Message
                    : UFeelText.EyeTrackingCalibrationFailure(outcome.Diagnostics?.FailureReason ?? EyeTrackingCalibrationFailureReason.None));
            }
            catch (Exception)
            {
                toast.ShowMessage(Failed);
                throw;
            }
        }

        public void Tick(float deltaTime)
        {
            overlay.SetShown(visible);
            if (!overlay.IsShown)
                return;

            if (MenuKeys.Back())
            {
                GameSounds.Play(SoundCue.MenuBack);
                UFeelAPI.EyeTracking.CancelCalibration();
            }

            time += deltaTime;
            float pulse = 0.5f + (0.5f * Mathf.Sin(time * PulseSpeed));
            UiLayout.Place(target, new Vector2(targetPosition.X, 1f - targetPosition.Y), Vector2.Zero, Vector2.One * RingSize);
            target.Scale = Vector2.One * (1f + (0.12f * pulse));
            ring.SelfModulate = UiTheme.Fade(UiTheme.Accent, 0.6f + (0.4f * pulse));
            instruction.Text = instructionText;
            status.Text = statusText;
        }
    }
}
