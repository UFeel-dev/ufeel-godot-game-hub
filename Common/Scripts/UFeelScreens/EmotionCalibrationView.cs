using Godot;
using UFeel;

namespace GameHub.Common
{
    public sealed class EmotionCalibrationView : IEmotionCalibrationView
    {
        private const float ScrimOpacity = 0.94f;
        private const float FrameTop = 170f;
        private const float MaxFrameWidth = 640f;
        private const float MaxFrameHeight = 420f;
        private const float ProgressWidth = 640f;
        private const float ProgressHeight = 8f;

        private static readonly KeyHint[] Hints = { new("Cancel", 0, HintKey.Back) };

        private readonly Control root;
        private readonly TextureRect frame;
        private readonly Label emotion;
        private readonly Label instruction;
        private readonly Label status;
        private readonly TextureRect progressFill;

        private Vector2I frameSize;

        public EmotionCalibrationView(UiKit kit, Node parent)
        {
            root = UiKit.NewRect("EmotionCalibration", parent);
            UiLayout.Stretch(root);

            TextureRect scrim = kit.NewSolid("Scrim", root, UiTheme.Fade(UiTheme.Backdrop, ScrimOpacity));
            UiLayout.Stretch(scrim);

            Vector2 top = new(0.5f, 1f);
            Vector2 center = new(0.5f, 0.5f);
            Label title = kit.NewText("Title", root, UiTheme.Title, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(title, top, top, new Vector2(0f, -UiTheme.Margin), new Vector2(1200f, 60f));
            title.Text = "Emotion calibration";

            frame = UiKit.NewImage("Frame", root, kit.Sprites.Solid, Colors.White);
            frame.FlipH = true;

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
        }

        public void SetVisible(bool visible) => root.Visible = visible;

        public void Draw(string emotionText, string instructionText, string statusText, float progress)
        {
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
