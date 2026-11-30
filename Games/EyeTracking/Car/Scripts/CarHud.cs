using GameHub.Common;
using Godot;

namespace GameHub.Car
{
    public sealed class CarHud
    {
        private const float Width = 440f;
        private const float RowHeight = 40f;
        private const float ArrowSize = 22f;
        private const float SideArrowX = 110f;
        private const float Bottom = 84f;
        private const float ShadeDepth = 320f;
        private const float ShadeOpacity = 0.6f;
        private const float MarkerSize = 36f;
        private const float MarkerOpacity = 0.5f;
        private const float MarkerFollow = 8f;
        private const string DirectionInstructions = "Look up or down to shift, left or right to steer";
        private const string ScreenInstructions = "Look far left or right to turn, close your eyes to stop";
        private const string BrakeLabel = "Look here to brake, keep looking to reverse";
        private const float BrakeLabelInset = 10f;
        private const float BrakeLineOpacity = 0.35f;

        private static readonly string[] GearLabels = { "Drive", "Stop", "Reverse" };

        private readonly Control canvas;
        private readonly Label[] gears = new Label[GearLabels.Length];
        private readonly TextureRect up;
        private readonly TextureRect down;
        private readonly TextureRect left;
        private readonly TextureRect right;
        private readonly Label caption;
        private readonly TextureRect marker;
        private readonly Control brakeZone;
        private Vector2 markerAnchor = new(0.5f, 0.5f);
        private bool directions;
        private bool overturned;

        public CarHud(UiKit kit, Node owner)
        {
            canvas = UiCanvas.Create("CarHud", owner, UiCanvas.GameOrder);
            kit.NewShade("Shade", canvas, Side.Bottom, ShadeDepth, ShadeOpacity);

            Control pad = UiKit.NewRect("Gears", canvas);
            float height = (GearLabels.Length + 2) * RowHeight;
            UiLayout.Place(pad, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-UiTheme.Margin, Bottom), new Vector2(Width, height + RowHeight));

            up = Arrow(kit, pad, 0f, new Vector2(0f, -RowHeight / 2f));
            for (int i = 0; i < GearLabels.Length; i++)
            {
                gears[i] = kit.NewText(GearLabels[i], pad, UiTheme.Heading, true, TextAlign.Center, UiTheme.TextFaint);
                UiLayout.Row(gears[i], (i + 1) * RowHeight, RowHeight);
                gears[i].Text = GearLabels[i];
            }

            down = Arrow(kit, pad, 180f, new Vector2(0f, -(GearLabels.Length + 1.5f) * RowHeight));
            float middle = -(Row(Gear.Stop) + 1.5f) * RowHeight;
            left = Arrow(kit, pad, 90f, new Vector2(-SideArrowX, middle));
            right = Arrow(kit, pad, -90f, new Vector2(SideArrowX, middle));

            caption = kit.NewText("Caption", pad, UiTheme.Tiny, false, TextAlign.Center, UiTheme.TextDim);
            UiLayout.Row(caption, height, RowHeight);

            brakeZone = UiKit.NewRect("BrakeZone", canvas);
            UiLayout.SetAnchors(brakeZone, Vector2.Zero, new Vector2(1f, (1f - VehicleController.BrakeLine) / 2f));
            UiLayout.SetOffsets(brakeZone, Vector2.Zero, Vector2.Zero);
            TextureRect brakeLine = kit.NewSolid("Line", brakeZone, UiTheme.Fade(UiTheme.Warning, BrakeLineOpacity));
            UiLayout.SetAnchors(brakeLine, new Vector2(0f, 1f), Vector2.One);
            UiLayout.SetOffsets(brakeLine, new Vector2(0f, -2f), Vector2.Zero);
            Label brakeText = kit.NewText("Label", brakeZone, UiTheme.Small, true, TextAlign.TopLeft, UiTheme.Fade(UiTheme.Warning, MarkerOpacity));
            UiLayout.Place(brakeText, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(UiTheme.Margin, -BrakeLabelInset), new Vector2(Width * 2f, RowHeight));
            brakeText.Text = BrakeLabel;

            marker = UiKit.NewImage("Gaze", canvas, kit.Sprites.Ring, UiTheme.Fade(UiTheme.Accent, MarkerOpacity));
            UiLayout.SetSize(marker, Vector2.One * MarkerSize);

            SetVisible(false);
        }

        public void SetVisible(bool visible)
        {
            canvas.Visible = visible;
        }

        public void SetMode(bool directions)
        {
            this.directions = directions;
            ShowCaption();
            brakeZone.Visible = !directions;
        }

        public void SetOverturned(bool overturned)
        {
            if (this.overturned == overturned)
                return;

            this.overturned = overturned;
            ShowCaption();
        }

        private void ShowCaption()
        {
            if (overturned)
                caption.Text = $"Press {KeyBinds.Label(KeyAction.UprightCar)} to put the car back on its wheels";
            else
                caption.Text = directions ? DirectionInstructions : ScreenInstructions;
        }

        public void Set(Gear gear, int shiftDirection, float shiftProgress, int steering, Vector2? gaze, float deltaTime)
        {
            bool wasShown = marker.Visible;
            marker.Visible = gaze.HasValue;
            if (gaze.HasValue)
            {
                Vector2 target = new(0.5f + (gaze.Value.X * 0.5f), 0.5f - (gaze.Value.Y * 0.5f));
                markerAnchor = wasShown ? markerAnchor.Lerp(target, 1f - Mathf.Exp(-MarkerFollow * deltaTime)) : target;
                UiLayout.SetAnchors(marker, markerAnchor, markerAnchor);
                UiLayout.SetPosition(marker, Vector2.Zero);
            }

            for (int i = 0; i < gears.Length; i++)
                gears[i].SelfModulate = i == Row(gear) ? UiTheme.Accent : UiTheme.TextFaint;

            up.SelfModulate = ArrowColor(shiftDirection > 0, shiftProgress);
            down.SelfModulate = ArrowColor(shiftDirection < 0, shiftProgress);
            left.SelfModulate = steering < 0 ? UiTheme.Accent : UiTheme.TextFaint;
            right.SelfModulate = steering > 0 ? UiTheme.Accent : UiTheme.TextFaint;
        }

        private static int Row(Gear gear)
        {
            return (int)Gear.Drive - (int)gear;
        }

        private static Color ArrowColor(bool active, float progress)
        {
            return active ? UiTheme.Text.Lerp(UiTheme.Accent, progress) : UiTheme.TextFaint;
        }

        private static TextureRect Arrow(UiKit kit, Control parent, float angle, Vector2 position)
        {
            TextureRect arrow = UiKit.NewImage("Arrow", parent, kit.Sprites.Triangle, UiTheme.TextFaint);
            UiLayout.Place(arrow, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), position, Vector2.One * ArrowSize);
            UiLayout.SetRotation(arrow, angle);
            return arrow;
        }
    }
}
