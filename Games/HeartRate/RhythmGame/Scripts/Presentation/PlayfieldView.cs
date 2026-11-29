using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class PlayfieldView
    {
        public const float Width = LaneWidth * LaneMask.LaneCount;

        private const float LaneWidth = 120f;
        private const float JudgeY = 150f;
        private const float Height = 1080f;

        private const float Border = 2f;
        private const float TopY = Height + (NoteView.HeadSize / 2f);
        private const float TopFadeHeight = 160f;
        private const int BarLineCount = 8;
        private const float HealthWidth = 10f;
        private const float HealthHeight = 560f;
        private const float HealthGap = 16f;
        private const float LowHealth = 0.3f;
        private const float MidHealth = 0.6f;
        private const float KeyLabelFade = 3f;

        private static readonly Color HealthMid = new(0.98f, 0.86f, 0.35f, 1f);

        private readonly Control root;
        private readonly Control notesLayer;
        private readonly SpriteLibrary sprites;
        private readonly List<NoteView> views = new();
        private readonly ReceptorView[] receptors = new ReceptorView[LaneMask.LaneCount];
        private readonly Label[] keyLabels = new Label[LaneMask.LaneCount];
        private readonly TextureRect[] barLines = new TextureRect[BarLineCount];
        private readonly TextureRect judgeLine;
        private readonly TextureRect leftEdge;
        private readonly TextureRect rightEdge;
        private readonly TextureRect healthFill;
        private readonly Control progress;

        private NoteStyle style;
        private float keyLabelAlpha;
        private float keyLabelTarget;

        public PlayfieldView(UiKit kit, Node parent)
        {
            sprites = kit.Sprites;
            root = UiKit.NewRect("Playfield", parent);
            UiLayout.Place(root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.Zero, new Vector2(Width, Height));

            TextureRect background = kit.NewSolid("Background", root, UiTheme.Fade(UiTheme.Backdrop, 0.9f));
            UiLayout.Stretch(background);
            for (int lane = 1; lane < LaneMask.LaneCount; lane++)
                CreateLine(kit, "Divider", lane * LaneWidth, UiTheme.Fade(UiTheme.Text, 0.04f), 1f);
            leftEdge = CreateLine(kit, "Edge", -Border / 2f, UiTheme.Line, Border);
            rightEdge = CreateLine(kit, "Edge", Width + (Border / 2f), UiTheme.Line, Border);

            Control barLayer = CreateLayer("Bars");
            for (int i = 0; i < BarLineCount; i++)
            {
                barLines[i] = kit.NewSolid("BarLine", barLayer, UiTheme.Fade(UiTheme.Text, 0.07f));
                UiLayout.Place(barLines[i], Vector2.Zero, new Vector2(0f, 0.5f), Vector2.Zero, new Vector2(Width, 1f));
            }

            Control beamLayer = CreateLayer("Beams");
            judgeLine = kit.NewSolid("JudgeLine", root, UiTheme.Fade(UiTheme.Text, 0.5f));
            UiLayout.Place(judgeLine, Vector2.Zero, new Vector2(0f, 0.5f), new Vector2(0f, JudgeY), new Vector2(Width, 2f));
            Control receptorLayer = CreateLayer("Receptors");
            for (int lane = 0; lane < LaneMask.LaneCount; lane++)
            {
                receptors[lane] = new ReceptorView(beamLayer, receptorLayer, sprites, lane, LaneCenter(lane), JudgeY);
                keyLabels[lane] = kit.NewText("Key", receptorLayer, UiTheme.Heading, true, TextAlign.Center, UiTheme.Clear);
                UiLayout.Place(keyLabels[lane], Vector2.Zero, new Vector2(0.5f, 0.5f), new Vector2(LaneCenter(lane), JudgeY - 90f), new Vector2(LaneWidth, 40f));
            }

            notesLayer = CreateLayer("Notes");

            TextureRect topFade = UiKit.NewImage("TopFade", root, sprites.Fade, UiTheme.Backdrop);
            UiLayout.Place(topFade, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -TopFadeHeight / 2f), new Vector2(Width, TopFadeHeight));
            topFade.Scale = new Vector2(1f, -1f);

            TextureRect healthTrack = kit.NewSolid("Health", root, UiTheme.Fade(UiTheme.Text, 0.12f));
            UiLayout.Place(healthTrack, new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(HealthGap, JudgeY), new Vector2(HealthWidth, HealthHeight));
            healthFill = kit.NewSolid("Fill", healthTrack, UiTheme.Accent);
            UiLayout.Stretch(healthFill);

            progress = kit.NewSolid("Progress", root, UiTheme.Fade(UiTheme.Text, 0.35f));
            UiLayout.Place(progress, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.Zero, new Vector2(0f, 2f));

            SetStyle(style);
            root.Visible = false;
        }

        public static float LaneCenter(int lane)
        {
            return (lane + 0.5f) * LaneWidth;
        }

        public void SetVisible(bool visible)
        {
            root.Visible = visible;
        }

        public void SetStyle(NoteStyle value)
        {
            style = value;
            foreach (ReceptorView receptor in receptors)
                receptor.SetStyle(value, sprites);
            foreach (NoteView view in views)
                view.SetStyle(value);
        }

        public void SetKeyLabels(IReadOnlyList<string> labels, bool visible)
        {
            for (int lane = 0; lane < LaneMask.LaneCount; lane++)
                keyLabels[lane].Text = labels[lane];
            keyLabelTarget = visible ? 1f : 0f;
        }

        public void ShowKeyLabels(bool visible)
        {
            keyLabelTarget = visible ? 1f : 0f;
        }

        public void SetHealth(float health, float pulse)
        {
            UiLayout.SetAnchors(healthFill, Vector2.Zero, new Vector2(1f, Mathf.Clamp(health, 0f, 1f)));
            UiLayout.SetOffsetMax(healthFill, Vector2.Zero);
            if (health < LowHealth)
                healthFill.SelfModulate = UiTheme.Fade(UiTheme.Danger, 0.6f + (0.4f * pulse));
            else if (health < MidHealth)
                healthFill.SelfModulate = UiTheme.Danger.Lerp(HealthMid, (health - LowHealth) / (MidHealth - LowHealth));
            else
                healthFill.SelfModulate = HealthMid.Lerp(UiTheme.Accent, (health - MidHealth) / (1f - MidHealth));
        }

        public void SetProgress(float value)
        {
            UiLayout.SetSize(progress, new Vector2(Width * Mathf.Clamp(value, 0f, 1f), 2f));
        }

        public void Burst(int lane, Color color)
        {
            receptors[lane].Burst(color);
        }

        public void Render(double songTime, IReadOnlyList<PlayableNote> notes, double scrollTime, SongAnalysis? analysis)
        {
            float pixelsPerSecond = (float)((TopY - JudgeY) / scrollTime);
            int used = 0;
            foreach (PlayableNote note in notes)
            {
                if (note.IsCleared)
                    continue;

                float headY = note.IsHolding ? JudgeY : JudgeY + (float)((note.Time - songTime) * pixelsPerSecond);
                if (headY > TopY + NoteView.HeadSize)
                    break;

                float tailY = JudgeY + (float)((note.EndTime - songTime) * pixelsPerSecond);
                if (Mathf.Max(headY, tailY) < -NoteView.HeadSize)
                    continue;

                if (used == views.Count)
                    views.Add(new NoteView(notesLayer, sprites, style));
                views[used++].Show(headY, tailY, note.Lane, note.IsHold, note.IsHolding, note.IsBroken);
            }

            for (int i = used; i < views.Count; i++)
                views[i].Hide();

            RenderBars(songTime, pixelsPerSecond, analysis);
        }

        public void Tick(float deltaTime, ILaneInput input, float pulse, Color levelColor)
        {
            for (int lane = 0; lane < LaneMask.LaneCount; lane++)
                receptors[lane].Tick(deltaTime, input.IsHeld(lane), pulse);

            judgeLine.SelfModulate = UiTheme.Fade(UiTheme.Text.Lerp(levelColor, 0.5f), 0.45f + (0.35f * pulse));
            Color edge = UiTheme.Fade(levelColor, 0.25f + (0.25f * pulse));
            leftEdge.SelfModulate = edge;
            rightEdge.SelfModulate = edge;

            keyLabelAlpha = Mathf.MoveToward(keyLabelAlpha, keyLabelTarget, deltaTime * KeyLabelFade);
            for (int lane = 0; lane < LaneMask.LaneCount; lane++)
                keyLabels[lane].SelfModulate = UiTheme.Fade(UiTheme.Text, 0.8f * keyLabelAlpha);
        }

        public void Clear()
        {
            foreach (NoteView view in views)
                view.Hide();
            for (int i = 0; i < BarLineCount; i++)
                barLines[i].Visible = false;
        }

        private void RenderBars(double songTime, float pixelsPerSecond, SongAnalysis? analysis)
        {
            int first = analysis?.MeasureAt(songTime - (JudgeY / pixelsPerSecond)) ?? 0;
            for (int i = 0; i < BarLineCount; i++)
            {
                float y = analysis == null ? -1f : JudgeY + (float)((analysis.MeasureTime(first + i) - songTime) * pixelsPerSecond);
                bool visible = analysis != null && first + i >= 0 && y >= 0f && y <= Height;
                barLines[i].Visible = visible;
                if (visible)
                    UiLayout.SetPosition(barLines[i], new Vector2(0f, y));
            }
        }

        private TextureRect CreateLine(UiKit kit, string name, float x, Color color, float width)
        {
            TextureRect line = kit.NewSolid(name, root, color);
            UiLayout.Place(line, Vector2.Zero, new Vector2(0.5f, 0f), new Vector2(x, 0f), new Vector2(width, Height));
            return line;
        }

        private Control CreateLayer(string name)
        {
            Control layer = UiKit.NewRect(name, root);
            UiLayout.Stretch(layer);
            return layer;
        }
    }
}
