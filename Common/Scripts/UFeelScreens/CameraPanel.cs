using System.Collections.Generic;
using System.IO;
using Godot;
using UFeel;

namespace GameHub.Common
{
    public sealed class CameraPanel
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

        private readonly Control root;
        private readonly TextureRect image;
        private readonly Control face;
        private readonly StatView emotion;
        private readonly StatView eyes;
        private readonly StatView speech;
        private readonly StatView heartRate;
        private readonly Label details;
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
            details = kit.NewText("Details", root, UiTheme.Tiny, false, TextAlign.Left, UiTheme.TextDim);
            details.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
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

            EmotionResult emotions = UFeelAPI.Emotion.Current;
            emotion.Set(EmotionText(emotions));
            ShowFace(emotions.Face);
            eyes.Set(UFeelAPI.EyeTracking.Directions.ToString());
            speech.Set(SpeechText());
            heartRate.Set(HeartRateText(UFeelAPI.HeartRate.Current));
            details.Text = DetailsText();
            status.Text = StatusText();
        }

        private static string HeartRateText(uint bpm)
        {
            return bpm == 0 ? $"Code {UFeelAPI.HeartRate.PairingCode}" : $"{bpm} BPM";
        }

        private static string DetailsText()
        {
            List<string> parts = new();
            AddTiming(parts, "Emotions", DetectionType.Emotions);
            AddTiming(parts, "Eyes", DetectionType.EyeTracking);
            if (UFeelAPI.HeartRate.Variability is float rmssd)
                parts.Add($"HRV {rmssd:0} ms");

            return string.Join("  ·  ", parts);
        }

        private static void AddTiming(List<string> parts, string label, DetectionType feature)
        {
            FeatureTiming timing = UFeelAPI.Timing(feature);
            if (timing.HasResult)
                parts.Add($"{label} {timing.ProcessingTime.TotalMilliseconds:0} ms");
        }

        private static string StatusText()
        {
            if (!UFeelAPI.IsAvailable)
                return $"UFeel is unavailable: {UFeelAPI.StartError ?? "no consent"}";

            return UFeelAPI.StatusMessage
                ?? (UFeelAPI.DemoVideo is null ? string.Empty : $"Demo video: {Path.GetFileName(UFeelAPI.DemoVideo)}");
        }

        private static string SpeechText()
        {
            if (!UFeelAPI.SpeechToText.IsRunning)
                return "Off";

            string? current = UFeelAPI.SpeechToText.Current;
            return string.IsNullOrEmpty(current) ? "..." : current;
        }

        private static string EmotionText(EmotionResult emotions)
        {
            if (emotions.Dominant is not EmotionType dominant)
                return "None";

            string label = dominant.ToString().ToLowerInvariant();
            return emotions.Probabilities.TryGetValue(label, out float probability)
                ? $"{dominant} {probability:P0}"
                : dominant.ToString();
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

            float detailsTop = top + (2f * emotion.Height) + Gap;
            UiLayout.Place(details, topLeft, topLeft, new Vector2(Padding, -detailsTop), new Vector2(Inner, LineHeight));
            UiLayout.Place(status, topLeft, topLeft, new Vector2(Padding, -(detailsTop + LineHeight)), new Vector2(Inner, LineHeight));

            float height = detailsTop + (2f * LineHeight) + Padding;
            UiLayout.Place(root, Vector2.One, Vector2.One, new Vector2(-Offset, -Offset), new Vector2(Width, height));
        }
    }
}
