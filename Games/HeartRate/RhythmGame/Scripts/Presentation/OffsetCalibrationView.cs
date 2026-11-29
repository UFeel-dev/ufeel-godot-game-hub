using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class OffsetCalibrationView
    {
        private const float RingSize = 180f;
        private const float DotSize = 12f;
        private const float DotGap = 22f;

        private readonly Control root;
        private readonly TextureRect ring;
        private readonly TextureRect core;
        private readonly Label result;
        private readonly List<TextureRect> dots = new();

        public OffsetCalibrationView(UiKit kit, Node parent, int taps)
        {
            root = UiKit.NewRect("OffsetCalibration", parent);
            UiLayout.Stretch(root);

            Label title = kit.NewText("Title", root, UiTheme.Title, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(title, new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(900f, 60f));
            title.Text = "Audio offset";
            Label hint = kit.NewText("Hint", root, UiTheme.Body, false, TextAlign.Center, UiTheme.TextDim);
            UiLayout.Place(hint, new Vector2(0.5f, 0.5f), new Vector2(0f, 248f), new Vector2(900f, 36f));
            hint.Text = "Tap a lane key on every click.";

            ring = UiKit.NewImage("Ring", root, kit.Sprites.Ring, UiTheme.Text);
            UiLayout.Place(ring, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), Vector2.One * RingSize);
            core = UiKit.NewImage("Core", root, kit.Sprites.Circle, UiTheme.Accent);
            UiLayout.Place(core, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), Vector2.One * (RingSize * 0.5f));

            Control row = UiKit.NewRect("Progress", root);
            UiLayout.Place(row, new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), new Vector2(taps * DotGap, DotSize));
            for (int i = 0; i < taps; i++)
            {
                TextureRect dot = UiKit.NewImage("Dot", row, kit.Sprites.Circle, UiTheme.Line);
                UiLayout.Place(dot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(i * DotGap, 0f), Vector2.One * DotSize);
                dots.Add(dot);
            }

            result = kit.NewText("Result", root, UiTheme.Display, true, TextAlign.Center, UiTheme.Text);
            UiLayout.Place(result, new Vector2(0.5f, 0.5f), new Vector2(0f, -200f), new Vector2(600f, 90f));

            root.Visible = false;
        }

        public void SetVisible(bool visible)
        {
            root.Visible = visible;
        }

        public void SetBeat(float pulse)
        {
            ring.Scale = Vector2.One * (1f + (0.12f * pulse));
            ring.SelfModulate = UiTheme.Fade(UiTheme.Text, 0.25f + (0.6f * pulse));
            core.SelfModulate = UiTheme.Fade(UiTheme.Accent, 0.15f + (0.7f * pulse));
        }

        public void SetProgress(int taps)
        {
            for (int i = 0; i < dots.Count; i++)
                dots[i].SelfModulate = i < taps ? UiTheme.Accent : UiTheme.Line;
        }

        public void SetResult(string text)
        {
            result.Text = text;
        }
    }
}
