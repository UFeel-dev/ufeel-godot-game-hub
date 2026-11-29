using System;
using Godot;
using UFeel;

namespace GameHub.Common
{
    public sealed class EmotionCalibrationScreen : IEmotionCalibrationPresenter
    {
        private const float ScrimOpacity = 0.94f;
        private const float FrameTop = 170f;
        private const float MaxFrameWidth = 640f;
        private const float MaxFrameHeight = 420f;
        private const float ProgressWidth = 640f;
        private const float ProgressHeight = 8f;
        private const string HintText = "Emotions use the general model: press [b]F7[/b] to calibrate them to your face";
        private const string Unavailable = "UFeel is unavailable";
        private const string Failed = "Emotion calibration failed, see the console";
        private const string ResetDone = "Emotion calibration reset: emotions use the general model";
        private const string ResetKeptProfile = "Emotion calibration reset, but its profile could not be deleted";
        private const string ResetFailed = "Emotion calibration reset failed, see the console";

        private static readonly KeyHint[] Hints = { new("Cancel", 0, "Esc") };

        private readonly CalibrationOverlay overlay;
        private readonly TextureRect frame;
        private readonly Label emotion;
        private readonly Label instruction;
        private readonly Label status;
        private readonly TextureRect progressFill;
        private readonly CalibrationToast toast;

        private Vector2I frameSize;
        private string emotionText = string.Empty;
        private string instructionText = string.Empty;
        private string statusText = string.Empty;
        private float progress;
        private bool visible;
        private bool hinted;

        public EmotionCalibrationScreen(UiKit kit, Node parent, CalibrationToast toast)
        {
            this.toast = toast;
            Control root = UiKit.NewRect("EmotionCalibration", parent);
            UiLayout.Stretch(root);

            TextureRect scrim = kit.NewSolid("Scrim", root, UiTheme.Fade(UiTheme.Backdrop, ScrimOpacity));
            UiLayout.Stretch(scrim);

            Vector2 top = new(0.5f, 1f);
            Vector2 center = new(0.5f, 0.5f);
            Label title = kit.NewText("Title", root, UiTheme.Title, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(title, top, top, new Vector2(0f, -UiTheme.Margin), new Vector2(1200f, 60f));
            title.Text = "Emotion calibration";

            frame = UiKit.NewImage("Frame", root, kit.Sprites.Solid, Colors.White);

            emotion = kit.NewText("Emotion", root, UiTheme.Display, true, TextAlign.Center, UiTheme.Accent);
            UiLayout.Place(emotion, center, new Vector2(0f, -150f), new Vector2(1200f, 90f));
            instruction = kit.NewText("Instruction", root, UiTheme.Body, false, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(instruction, center, new Vector2(0f, -225f), new Vector2(1400f, 40f));

            TextureRect track = kit.NewSolid("Progress", root, UiTheme.Line);
            UiLayout.Place(track, center, new Vector2(0f, -280f), new Vector2(ProgressWidth, ProgressHeight));
            progressFill = kit.NewSolid("Fill", track, UiTheme.Accent);
            UiLayout.Stretch(progressFill);

            status = kit.NewText("Status", root, UiTheme.Small, false, TextAlign.Center, UiTheme.TextDim);
            UiLayout.Place(status, center, new Vector2(0f, -320f), new Vector2(1400f, 32f));

            KeyBar keys = new(kit, root);
            keys.Set(Hints);

            LayoutFrame();
            overlay = new CalibrationOverlay(root);
        }

        public bool IsShown => overlay.IsShown;

        void IEmotionCalibrationPresenter.Show() => visible = true;

        void IEmotionCalibrationPresenter.Hide() => visible = false;

        void IEmotionCalibrationPresenter.ShowEmotion(EmotionType value) => emotionText = value.ToString();

        void IEmotionCalibrationPresenter.ShowProgress(float fraction) => progress = Mathf.Clamp(fraction, 0f, 1f);

        void IEmotionCalibrationPresenter.ShowInstruction(string text) => instructionText = text;

        void IEmotionCalibrationPresenter.ShowStatus(string text) => statusText = text;

        public async void Begin()
        {
            if (UFeelAPI.Emotion.IsCalibrating)
                return;

            if (!UFeelAPI.IsAvailable)
            {
                toast.ShowMessage(Unavailable);
                return;
            }

            try
            {
                EmotionCalibrationResult outcome = await UFeelAPI.Emotion.CalibrateAsync(this);
                toast.ShowMessage(outcome.Succeeded || outcome.Cancelled
                    ? outcome.Message
                    : UFeelText.EmotionCalibrationFailure(outcome.Diagnostics?.FailureReason ?? EmotionCalibrationFailureReason.None));
            }
            catch (Exception)
            {
                toast.ShowMessage(Failed);
                throw;
            }
        }

        public async void Reset()
        {
            if (!UFeelAPI.IsAvailable)
            {
                toast.ShowMessage(Unavailable);
                return;
            }

            try
            {
                toast.ShowMessage(await UFeelAPI.Emotion.ResetCalibrationAsync() ? ResetDone : ResetKeptProfile);
            }
            catch (Exception)
            {
                toast.ShowMessage(ResetFailed);
                throw;
            }
        }

        public void Tick()
        {
            overlay.SetShown(visible);
            if (!overlay.IsShown)
            {
                ShowHintOnce();
                return;
            }

            if (MenuKeys.Back())
            {
                GameSounds.Play(SoundCue.MenuBack);
                UFeelAPI.Emotion.CancelCalibration();
            }

            Texture2D? texture = UFeelAPI.CameraFeed.Frame;
            frame.Texture = texture;
            Vector2I size = texture != null ? new Vector2I(texture.GetWidth(), texture.GetHeight()) : Vector2I.Zero;
            if (size != frameSize)
            {
                frameSize = size;
                LayoutFrame();
            }

            emotion.Text = emotionText;
            instruction.Text = instructionText;
            status.Text = statusText;
            UiLayout.SetAnchors(progressFill, Vector2.Zero, new Vector2(progress, 1f));
            UiLayout.SetOffsetMax(progressFill, Vector2.Zero);
        }

        private void ShowHintOnce()
        {
            if (hinted || toast.IsShowingMessage || !UFeelAPI.IsAvailable || UFeelAPI.Emotion.IsCalibrated || !UFeelAPI.Emotion.IsInUse)
                return;

            hinted = true;
            toast.ShowMessage(HintText);
        }

        private void LayoutFrame()
        {
            Vector2 size = Vector2.Zero;
            if (frameSize.X > 0 && frameSize.Y > 0)
            {
                float scale = Mathf.Min(MaxFrameWidth / frameSize.X, MaxFrameHeight / frameSize.Y);
                size = new Vector2(frameSize.X * scale, frameSize.Y * scale);
            }

            frame.Visible = size.X > 0f;
            Vector2 top = new(0.5f, 1f);
            UiLayout.Place(frame, top, top, new Vector2(0f, -FrameTop), size);
        }
    }
}
