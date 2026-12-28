using Godot;

namespace GameHub.Common
{
    public sealed class EyeTrackingCalibrationView : IEyeTrackingCalibrationView
    {
        private const float ScrimOpacity = 0.94f;
        private const float RingSize = 64f;
        private const float DiscSize = 40f;
        private const float CoreSize = 10f;

        private static readonly KeyHint[] Hints = { new("Cancel", 0, HintKey.Back) };

        private readonly Control root;
        private readonly Control target;
        private readonly TextureRect ring;
        private readonly Label instruction;
        private readonly Label status;

        public EyeTrackingCalibrationView(UiKit kit, Node parent)
        {
            root = UiKit.NewRect("EyeTrackingCalibration", parent);
            UiLayout.Stretch(root);

            TextureRect scrim = kit.NewSolid("Scrim", root, UiTheme.Fade(UiTheme.Backdrop, ScrimOpacity));
            UiLayout.Stretch(scrim);

            Vector2 center = new(0.5f, 0.5f);
            Label title = kit.NewText("Title", root, UiTheme.Title, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(title, center, new Vector2(0f, 110f), new Vector2(1200f, 60f));
            title.Text = "Eye-tracking calibration";

            instruction = kit.NewText("Instruction", root, UiTheme.Body, false, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(instruction, center, new Vector2(0f, -110f), new Vector2(1400f, 40f));
            status = kit.NewText("Status", root, UiTheme.Small, false, TextAlign.Center, UiTheme.TextDim);
            UiLayout.Place(status, center, new Vector2(0f, -156f), new Vector2(1400f, 32f));

            target = UiKit.NewRect("Target", root);
            UiLayout.SetSize(target, Vector2.One * RingSize);
            ring = UiKit.NewImage("Ring", target, kit.Sprites[UiIcon.Ring], UiTheme.Accent);
            UiLayout.Stretch(ring);
            TextureRect disc = UiKit.NewImage("Disc", target, kit.Sprites[UiIcon.Circle], UiTheme.Fade(UiTheme.Accent, 0.3f));
            UiLayout.Place(disc, center, Vector2.Zero, Vector2.One * DiscSize);
            TextureRect core = UiKit.NewImage("Core", target, kit.Sprites[UiIcon.Circle], UiTheme.Text);
            UiLayout.Place(core, center, Vector2.Zero, Vector2.One * CoreSize);

            Control bottom = UiKit.NewRect("Keys", root);
            UiLayout.Place(bottom, center, new Vector2(-130f, -270f), Vector2.Zero);
            KeyBar keys = new(kit, bottom);
            keys.Set(Hints);
        }

        public void SetVisible(bool visible) => root.Visible = visible;

        public void Draw(float x, float y, float pulse, string instructionText, string statusText)
        {
            UiLayout.Place(target, new Vector2(x, 1f - y), Vector2.Zero, Vector2.One * RingSize);
            target.Scale = Vector2.One * (1f + (0.12f * pulse));
            ring.SelfModulate = UiTheme.Fade(UiTheme.Accent, 0.6f + (0.4f * pulse));
            instruction.Text = instructionText;
            status.Text = statusText;
        }
    }
}
