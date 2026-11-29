using System;
using System.Globalization;
using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class HudView
    {
        private const float PopSeconds = 0.08f;
        private const float JudgementPop = 1.2f;
        private const float ComboPop = 1.08f;
        private const float JudgementHold = 0.45f;
        private const float JudgementFade = 0.25f;
        private const float HeartGap = 56f;
        private const float HeartY = 150f;

        private readonly Control root;
        private readonly Label combo;
        private readonly Label judgement;
        private readonly HitErrorBar timingBar;
        private readonly Label score;
        private readonly Label accuracy;
        private readonly HeartView heart;

        private float judgementAge = float.MaxValue;
        private float comboAge = float.MaxValue;
        private long shownScore = -1;
        private int shownAccuracy = -1;
        private int shownCombo = -1;

        public HudView(UiKit kit, Node parent)
        {
            root = UiKit.NewRect("Hud", parent);
            UiLayout.Stretch(root);

            combo = kit.NewText("Combo", root, 72f, true, TextAlign.Center, UiTheme.Fade(UiTheme.Text, 0.85f));
            UiLayout.SetSize(combo, new Vector2(PlayfieldView.Width, 90f));
            judgement = kit.NewText("Judgement", root, 40f, true, TextAlign.Center, UiTheme.Clear);
            UiLayout.SetSize(judgement, new Vector2(PlayfieldView.Width, 56f));
            timingBar = new HitErrorBar(kit, root);

            score = kit.NewText("Score", root, UiTheme.Title, true, TextAlign.TopRight, UiTheme.Text);
            UiLayout.Place(score, Vector2.One, Vector2.One, new Vector2(-UiTheme.Margin, -44f), new Vector2(520f, 60f));
            accuracy = kit.NewText("Accuracy", root, UiTheme.Body, false, TextAlign.TopRight, UiTheme.TextDim);
            UiLayout.Place(accuracy, Vector2.One, Vector2.One, new Vector2(-UiTheme.Margin, -104f), new Vector2(520f, 36f));

            heart = new HeartView(kit, root, true);
            UiLayout.Place(heart.Root, new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(-(PlayfieldView.Width / 2f) - HeartGap, HeartY), UiLayout.GetSize(heart.Root));

            ApplyLayout();
            root.Visible = false;
        }

        public void SetVisible(bool visible)
        {
            root.Visible = visible;
        }

        public Control ElementRect(HudElement element)
        {
            return element switch
            {
                HudElement.Combo => combo,
                HudElement.Judgement => judgement,
                _ => timingBar.Root,
            };
        }

        public void ApplyLayout()
        {
            for (int i = 0; i < HudLayout.ElementCount; i++)
                SetElementY((HudElement)i, HudLayout.Y((HudElement)i));
        }

        public void SetElementY(HudElement element, float y)
        {
            Control rect = ElementRect(element);
            UiLayout.Place(rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), UiLayout.GetSize(rect));
        }

        public void ResetRun()
        {
            judgementAge = float.MaxValue;
            comboAge = float.MaxValue;
            shownScore = -1;
            shownAccuracy = -1;
            shownCombo = -1;
            timingBar.Clear();
        }

        public void ShowJudgement(in JudgementEvent judgementEvent)
        {
            judgement.Text = RhythmTheme.JudgementLabel(judgementEvent.Judgement);
            judgement.SelfModulate = RhythmTheme.Judgement(judgementEvent.Judgement);
            judgementAge = 0f;
            if (!judgementEvent.IsTail)
                timingBar.Add(judgementEvent.Offset, judgementEvent.Judgement);
        }

        public void Tick(float deltaTime, ScoreKeeper keeper)
        {
            UpdateScore(keeper);

            comboAge += deltaTime;
            combo.Scale = Vector2.One * Mathf.Lerp(ComboPop, 1f, Mathf.Min(comboAge / PopSeconds, 1f));

            judgementAge += deltaTime;
            judgement.Modulate = UiTheme.Fade(Colors.White, 1f - Mathf.Clamp((judgementAge - JudgementHold) / JudgementFade, 0f, 1f));
            judgement.Scale = Vector2.One * Mathf.Lerp(JudgementPop, 1f, Mathf.Min(judgementAge / PopSeconds, 1f));
            timingBar.Tick(deltaTime);
        }

        public void TickHeart(float deltaTime, float bpm, bool hasReading, float pulse, float level, float rate, bool flat)
        {
            Color color = RhythmTheme.Level(level);
            string caption = FormattableString.Invariant($"Level [color=#{UiTheme.Hex(color)}]{level:0.0}[/color]");
            if (rate > 0f)
                caption += FormattableString.Invariant($"   Speed x{rate:0.00}");
            heart.Tick(deltaTime, bpm, hasReading, pulse, color, caption, flat);
        }

        private void UpdateScore(ScoreKeeper keeper)
        {
            if (keeper.Score != shownScore)
            {
                shownScore = keeper.Score;
                score.Text = keeper.Score.ToString("N0", CultureInfo.InvariantCulture);
            }

            int hundredths = (int)Math.Round(keeper.Accuracy * 10000d);
            if (hundredths != shownAccuracy)
            {
                shownAccuracy = hundredths;
                accuracy.Text = (hundredths / 100d).ToString("0.00", CultureInfo.InvariantCulture) + "%";
            }

            if (keeper.Combo == shownCombo)
                return;

            if (keeper.Combo > shownCombo)
                comboAge = 0f;
            shownCombo = keeper.Combo;
            combo.Text = keeper.Combo >= 2 ? keeper.Combo.ToString(CultureInfo.InvariantCulture) : string.Empty;
        }
    }
}
