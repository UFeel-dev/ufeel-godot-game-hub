using System.Collections.Generic;
using GameHub.Platform;
using Godot;
using UFeel;

namespace GameHub.Common
{
    public sealed class CameraPanel : ICameraPanel
    {
        private const float Width = 480f;
        private const float Padding = 18f;
        private const float Gap = 10f;
        private const float Offset = 24f;
        private const float PanelOpacity = 0.96f;
        private const float Inner = Width - (2f * Padding);
        private const float LabelWidth = 210f;
        private const float RowHeight = 36f;
        private const float FaceLine = 2f;
        private const float LineHeight = 28f;
        private const int MaxRows = 13;

        private readonly Control root;
        private readonly TextureRect image;
        private readonly Control face;
        private readonly GodotUiDrawing hands;
        private readonly Label[] labels = new Label[MaxRows];
        private readonly Label[] values = new Label[MaxRows];
        private readonly TextureRect[] lines = new TextureRect[MaxRows];
        private readonly List<(string Label, string Value)> rows = new();
        private readonly Label status;

        private Vector2I frameSize;
        private int shownRows = -1;
        private bool shownStatus;

        public CameraPanel(UiKit kit, Node parent)
        {
            root = UiKit.NewRect("Camera", parent);

            Panel panel = kit.NewRounded("Panel", root, UiTheme.Fade(UiTheme.Backdrop, PanelOpacity), 14f);
            UiLayout.Stretch(panel);

            image = UiKit.NewImage("Frame", root, kit.Sprites.Solid, Colors.White);
            image.FlipH = true;
            face = FaceOutline(image);
            hands = new GodotUiDrawing(UiKit.NewRect("Hands", image), default, kit);

            for (int i = 0; i < MaxRows; i++)
            {
                lines[i] = kit.NewSolid("Line", root, UiTheme.Line);
                labels[i] = kit.NewText("Label", root, UiTheme.Small, false, TextAlign.Left, UiTheme.TextDim);
                values[i] = kit.NewText("Value", root, UiTheme.Small, true, TextAlign.Right, UiTheme.Text);
                values[i].TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            }

            status = kit.NewText("Status", root, UiTheme.Tiny, false, TextAlign.Left, UiTheme.Warning);
            status.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;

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

            IUFeel ufeel = HubServices.UFeel;
            ShowFace(ufeel.Emotions.Face);
            CameraReadout.Rows(ufeel, rows);
            int count = Mathf.Min(rows.Count, MaxRows);
            for (int i = 0; i < count; i++)
            {
                labels[i].Text = rows[i].Label;
                values[i].Text = rows[i].Value;
            }

            status.Text = CameraReadout.Status(ufeel);
            bool hasStatus = status.Text.Length > 0;
            if (size != frameSize || count != shownRows || hasStatus != shownStatus)
            {
                frameSize = size;
                shownRows = count;
                shownStatus = hasStatus;
                Layout();
            }

            HandDrawing.OverCamera(hands, ufeel.HandTracking, ufeel.BodyTracking, image.Size.ToNumerics());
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

            face.AnchorLeft = 1f - value.X - value.Width;
            face.AnchorTop = value.Y;
            face.AnchorRight = 1f - value.X;
            face.AnchorBottom = value.Y + value.Height;
            face.OffsetLeft = 0f;
            face.OffsetTop = 0f;
            face.OffsetRight = 0f;
            face.OffsetBottom = 0f;
        }

        private void Layout()
        {
            float imageHeight = frameSize.X > 0 ? Inner * frameSize.Y / frameSize.X : 0f;
            image.Visible = imageHeight > 0f;
            Vector2 topLeft = new(0f, 1f);
            UiLayout.Place(image, topLeft, topLeft, new Vector2(Padding, -Padding), new Vector2(Inner, imageHeight));

            float top = Padding + (imageHeight > 0f ? imageHeight + Gap : 0f);
            for (int i = 0; i < MaxRows; i++)
            {
                bool visible = i < shownRows;
                labels[i].Visible = visible;
                values[i].Visible = visible;
                lines[i].Visible = visible && i > 0;
                if (!visible)
                    continue;

                float y = top + (i * RowHeight);
                UiLayout.Place(lines[i], topLeft, topLeft, new Vector2(Padding, -y), new Vector2(Inner, 1f));
                UiLayout.Place(labels[i], topLeft, topLeft, new Vector2(Padding, -y), new Vector2(LabelWidth, RowHeight));
                UiLayout.Place(values[i], topLeft, topLeft, new Vector2(Padding + LabelWidth, -y), new Vector2(Inner - LabelWidth, RowHeight));
            }

            float bottom = top + (shownRows * RowHeight);
            status.Visible = shownStatus;
            if (shownStatus)
            {
                UiLayout.Place(status, topLeft, topLeft, new Vector2(Padding, -(bottom + 4f)), new Vector2(Inner, LineHeight));
                bottom += LineHeight + 4f;
            }

            UiLayout.Place(root, Vector2.One, Vector2.One, new Vector2(-Offset, -Offset), new Vector2(Width, bottom + Padding - 6f));
        }
    }
}
