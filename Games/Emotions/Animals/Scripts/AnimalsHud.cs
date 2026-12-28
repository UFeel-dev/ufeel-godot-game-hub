using System;
using System.Globalization;
using GameHub.Common;
using Godot;

namespace GameHub.Animals
{
    public sealed class AnimalsHud
    {
        private const float StatWidth = 320f;
        private const float StatTop = 44f;
        private const float StatGap = 16f;
        private const float MeterWidth = 720f;
        private const float MeterBottom = 64f;
        private const float TopShadeDepth = 260f;
        private const float BottomShadeDepth = 220f;
        private const float ShadeOpacity = 0.6f;
        private const float CardOpacity = 0.55f;
        private const float LevelCountScale = 0.6f;
        private const int WarningSeconds = 10;

        private readonly int levelCount;
        private readonly StatView score;
        private readonly StatView time;
        private readonly StatView level;
        private readonly MeterView meter;
        private readonly TitleCard card;

        private int shownSeconds = -1;

        public AnimalsHud(UiKit kit, Node owner, int levelCount)
        {
            this.levelCount = levelCount;
            Control canvas = UiCanvas.Create("AnimalsHud", owner, UiCanvas.GameOrder);
            kit.NewShade("TopShade", canvas, Side.Top, TopShadeDepth, ShadeOpacity);
            kit.NewShade("BottomShade", canvas, Side.Bottom, BottomShadeDepth, ShadeOpacity);

            score = new StatView(kit, canvas, "matched", true, UiTheme.Title);
            UiLayout.Place(score.Root, Vector2.One, Vector2.One, new Vector2(-UiTheme.Margin, -StatTop), new Vector2(StatWidth, score.Height));
            time = new StatView(kit, canvas, string.Empty, true);
            UiLayout.Place(time.Root, Vector2.One, Vector2.One, new Vector2(-UiTheme.Margin, -(StatTop + score.Height + StatGap)), new Vector2(StatWidth, time.Height));
            level = new StatView(kit, canvas, "Level", false, UiTheme.Title, true);
            UiLayout.Place(level.Root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(UiTheme.Margin, -StatTop), new Vector2(StatWidth, level.Height));

            meter = new MeterView(kit, canvas, MeterWidth, 200f, 90f);
            UiLayout.Place(meter.Root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, MeterBottom), UiLayout.GetSize(meter.Root));
            meter.Root.Visible = false;

            card = new TitleCard(kit, canvas, CardOpacity);
            SetScore(0);
        }

        public void SetLevel(int value)
        {
            int size = Mathf.RoundToInt(UiTheme.Title * LevelCountScale);
            level.Set(FormattableString.Invariant($"{value}[font_size={size}][color=#{UiTheme.Hex(UiTheme.TextDim)}] / {levelCount}[/color][/font_size]"));
        }

        public void SetScore(int value)
        {
            score.Set(value.ToString(CultureInfo.InvariantCulture));
        }

        public void SetTime(float seconds)
        {
            int whole = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            if (whole == shownSeconds)
                return;

            shownSeconds = whole;
            time.Set(FormattableString.Invariant($"{whole / 60}:{whole % 60:00}"), whole <= WarningSeconds ? UiTheme.Danger : UiTheme.Text);
        }

        public void ShowAnimal(string animal)
        {
            meter.SetLabel(animal);
            meter.Set(0f, "0%", UiTheme.Danger, true);
            meter.SetEmphasis(false);
            meter.Root.Visible = true;
        }

        public void HideAnimal()
        {
            meter.Root.Visible = false;
        }

        public void SetProgress(float progress, bool matching)
        {
            meter.Set(progress, FormattableString.Invariant($"{Mathf.RoundToInt(progress * 100f)}%"), matching ? UiTheme.Accent : UiTheme.Danger);
            meter.SetEmphasis(matching);
        }

        public void ShowCard(string title, string subtitle, Color accent)
        {
            card.Show(title, subtitle, accent);
        }

        public void HideCard()
        {
            card.Hide();
        }

        public void Tick(float deltaTime)
        {
            meter.Tick(deltaTime);
            card.Tick(deltaTime);
        }
    }
}
