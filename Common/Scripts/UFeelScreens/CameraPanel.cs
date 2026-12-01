using GameHub.Platform;
using Godot;
using UFeel;

namespace GameHub.Common
{
    public sealed class CameraPanel : ICameraPanel
    {
        private const float Width = 420f;
        private const float Padding = 18f;
        private const float Gap = 14f;
        private const float Offset = 24f;
        private const float PanelOpacity = 0.96f;
        private const float Inner = Width - (2f * Padding);
        private const float Column = (Inner - Gap) / 2f;
        private const float FaceLine = 2f;
        private const float LineHeight = 28f;
        private const float VariabilityWidth = 80f;

        private readonly Control root;
        private readonly TextureRect image;
        private readonly Control face;
        private readonly StatView emotion;
        private readonly StatView eyes;
        private readonly StatView speech;
        private readonly StatView heartRate;
        private readonly StatView processing;
        private readonly StatView variability;
        private readonly Label status;

        private Vector2I frameSize;

        public CameraPanel(UiKit kit, Node parent)
        {
            root = UiKit.NewRect("Camera", parent);

            Panel panel = kit.NewRounded("Panel", root, UiTheme.Fade(UiTheme.Backdrop, PanelOpacity), 14f);
            UiLayout.Stretch(panel);

            image = UiKit.NewImage("Frame", root, kit.Sprites.Solid, Colors.White);
            face = FaceOutline(image);

            emotion = Stat(kit, "Emotion");
            eyes = Stat(kit, "Eye tracking");
            speech = Stat(kit, "Speech");
            heartRate = Stat(kit, "Heart rate");
            processing = Stat(kit, "Processing time", false, Inner - VariabilityWidth - Gap);
            variability = Stat(kit, "HRV", true, VariabilityWidth);
            status = kit.NewText("Status", root, UiTheme.Tiny, false, TextAlign.Left, UiTheme.Warning);
            status.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;

            Layout();
            root.Visible = false;
        }

        public bool IsVisible => root.Visible;

        public void Toggle()
        {
            root.Visible = !IsVisible;
        }

        public void Tick()
        {
            if (!IsVisible)
                return;

            Texture2D? frame = UFeelAPI.CameraFeed.Frame;
            image.Texture = frame;
            Vector2I size = frame != null ? new Vector2I(frame.GetWidth(), frame.GetHeight()) : Vector2I.Zero;
            if (size != frameSize)
            {
                frameSize = size;
                Layout();
            }

            IUFeel ufeel = HubServices.UFeel;
            EmotionResult emotions = ufeel.Emotions;
            emotion.Set(CameraReadout.Emotion(emotions));
            ShowFace(emotions.Face);
            eyes.Set(ufeel.EyeTracking.Directions.ToString());
            speech.Set(CameraReadout.Speech(ufeel));
            heartRate.Set(CameraReadout.HeartRate(ufeel));
            processing.Set(CameraReadout.ProcessingTime(ufeel));
            string? hrv = CameraReadout.HeartRateVariability(ufeel);
            variability.Root.Visible = hrv != null;
            variability.Set(hrv ?? string.Empty);
            status.Text = CameraReadout.Status(ufeel);
        }

        private static Control FaceOutline(Control parent)
        {
            Control outline = new() { Name = "Face", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
            parent.AddChild(outline);

            (Vector4 Anchors, Vector4 Offsets)[] edges =
            {
                (new Vector4(0f, 0f, 1f, 0f), new Vector4(0f, 0f, 0f, FaceLine)),
                (new Vector4(0f, 1f, 1f, 1f), new Vector4(0f, -FaceLine, 0f, 0f)),
                (new Vector4(0f, 0f, 0f, 1f), new Vector4(0f, 0f, FaceLine, 0f)),
                (new Vector4(1f, 0f, 1f, 1f), new Vector4(-FaceLine, 0f, 0f, 0f)),
            };

            foreach ((Vector4 anchors, Vector4 offsets) in edges)
            {
                ColorRect edge = new() { Name = "Edge", Color = UiTheme.Accent, MouseFilter = Control.MouseFilterEnum.Ignore };
                outline.AddChild(edge);
                edge.AnchorLeft = anchors.X;
                edge.AnchorTop = anchors.Y;
                edge.AnchorRight = anchors.Z;
                edge.AnchorBottom = anchors.W;
                edge.OffsetLeft = offsets.X;
                edge.OffsetTop = offsets.Y;
                edge.OffsetRight = offsets.Z;
                edge.OffsetBottom = offsets.W;
            }

            return outline;
        }

        private void ShowFace(FaceBox? box)
        {
            face.Visible = box.HasValue && image.Visible;
            if (box is not FaceBox value)
                return;

            face.AnchorLeft = value.X;
            face.AnchorTop = value.Y;
            face.AnchorRight = value.X + value.Width;
            face.AnchorBottom = value.Y + value.Height;
            face.OffsetLeft = 0f;
            face.OffsetTop = 0f;
            face.OffsetRight = 0f;
            face.OffsetBottom = 0f;
        }

        private StatView Stat(UiKit kit, string caption)
        {
            StatView stat = new(kit, root, caption, false, UiTheme.Body);
            UiLayout.SetSize(stat.Root, new Vector2(Column, stat.Height));
            return stat;
        }

        private StatView Stat(UiKit kit, string caption, bool alignRight, float width)
        {
            StatView stat = new(kit, root, caption, alignRight, UiTheme.Small);
            UiLayout.SetSize(stat.Root, new Vector2(width, stat.Height));
            return stat;
        }

        private void Layout()
        {
            float imageHeight = frameSize.X > 0 ? Inner * frameSize.Y / frameSize.X : 0f;
            image.Visible = imageHeight > 0f;
            Vector2 topLeft = new(0f, 1f);
            UiLayout.Place(image, topLeft, topLeft, new Vector2(Padding, -Padding), new Vector2(Inner, imageHeight));

            float top = Padding + (imageHeight > 0f ? imageHeight + Gap : 0f);
            StatView[] stats = { emotion, eyes, speech, heartRate };
            for (int i = 0; i < stats.Length; i++)
            {
                float x = Padding + ((i % 2) * (Column + Gap));
                float y = top + (i / 2 * (stats[i].Height + Gap));
                UiLayout.Place(stats[i].Root, topLeft, topLeft, new Vector2(x, -y), UiLayout.GetSize(stats[i].Root));
            }

            float extrasTop = top + (2f * (emotion.Height + Gap));
            UiLayout.Place(processing.Root, topLeft, topLeft, new Vector2(Padding, -extrasTop), UiLayout.GetSize(processing.Root));
            UiLayout.Place(variability.Root, topLeft, topLeft, new Vector2(Padding + Inner - VariabilityWidth, -extrasTop), UiLayout.GetSize(variability.Root));

            float statusTop = extrasTop + processing.Height;
            UiLayout.Place(status, topLeft, topLeft, new Vector2(Padding, -statusTop), new Vector2(Inner, LineHeight));

            float height = statusTop + LineHeight + Padding;
            UiLayout.Place(root, Vector2.One, Vector2.One, new Vector2(-Offset, -Offset), new Vector2(Width, height));
        }
    }
}
