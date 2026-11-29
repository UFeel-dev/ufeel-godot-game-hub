using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class DensityStrip
    {
        private const float BarGap = 1f;
        private const float ProgressHeight = 2f;

        private readonly UiKit kit;
        private readonly Control area;
        private readonly List<TextureRect> highBars = new();
        private readonly List<TextureRect> lowBars = new();
        private readonly Control progress;

        public DensityStrip(UiKit kit, Control area)
        {
            this.kit = kit;
            this.area = area;
            progress = kit.NewSolid("Progress", area, UiTheme.Accent);
            UiLayout.Place(progress, Vector2.Zero, Vector2.Zero, Vector2.Zero, new Vector2(0f, ProgressHeight));
        }

        public void SetProgress(float value)
        {
            progress.Visible = value < 1f;
            UiLayout.SetSize(progress, new Vector2(area.Size.X * Mathf.Clamp(value, 0f, 1f), ProgressHeight));
            SetBars(0, highBars);
            SetBars(0, lowBars);
        }

        public void Set(ChartSet set, float lowLevel, float highLevel, Color color)
        {
            progress.Visible = false;
            ChartLayer low = set.LayerFor(lowLevel);
            ChartLayer high = set.LayerFor(highLevel);
            int measures = set.Analysis.MeasureCount;
            int peak = 1;
            for (int measure = 0; measure < measures; measure++)
                peak = Mathf.Max(peak, high.NotesInMeasure(measure));

            SetBars(measures, highBars);
            SetBars(measures, lowBars);
            float width = area.Size.X / Mathf.Max(1, measures);
            float height = area.Size.Y;
            for (int measure = 0; measure < measures; measure++)
            {
                Size(highBars[measure], measure, width, height * high.NotesInMeasure(measure) / peak, UiTheme.Fade(color, 0.22f));
                Size(lowBars[measure], measure, width, height * low.NotesInMeasure(measure) / peak, UiTheme.Fade(color, 0.85f));
            }
        }

        private static void Size(TextureRect bar, int index, float width, float height, Color color)
        {
            UiLayout.SetPosition(bar, new Vector2(index * width, 0f));
            UiLayout.SetSize(bar, new Vector2(Mathf.Max(1f, width - BarGap), Mathf.Max(1f, height)));
            bar.SelfModulate = color;
        }

        private void SetBars(int count, List<TextureRect> bars)
        {
            while (bars.Count < count)
            {
                TextureRect bar = kit.NewSolid("Bar", area, UiTheme.Clear);
                UiLayout.Place(bar, Vector2.Zero, Vector2.Zero, Vector2.Zero, Vector2.Zero);
                bars.Add(bar);
            }

            for (int i = 0; i < bars.Count; i++)
                bars[i].Visible = i < count;
        }
    }
}
