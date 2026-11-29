using System;
using System.Collections.Generic;
using System.Globalization;
using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class ResultsView
    {
        private const float LeftWidth = 620f;
        private const float GraphWidth = 720f;
        private const float GraphHeight = 300f;
        private const float ColumnWidth = 118f;
        private const float MinBpmRange = 10f;
        private const int GridLines = 4;
        private const float PeakSize = 12f;

        private readonly Control root;
        private readonly Label songTitle;
        private readonly Label songInfo;
        private readonly Label grade;
        private readonly Label tag;
        private readonly Label accuracy;
        private readonly Label score;
        private readonly Label combo;
        private readonly Label[] counts = new Label[5];
        private readonly Control graph;
        private readonly LineGraph bpmLine;
        private readonly LineGraph levelLine;
        private readonly RichTextLabel bpmLegend;
        private readonly RichTextLabel levelLegend;
        private readonly RichTextLabel summary;
        private readonly List<Vector2> points = new(256);
        private readonly Label[] scale = new Label[GridLines + 1];
        private readonly Control peakDot;
        private readonly Label peakLabel;

        public ResultsView(UiKit kit, Node parent)
        {
            root = UiKit.NewRect("Results", parent);
            UiLayout.Stretch(root);

            Control left = UiKit.NewRect("Summary", root);
            UiLayout.Place(left, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(UiTheme.Margin + 22f, 20f), new Vector2(LeftWidth, 700f));
            songTitle = Line(kit, left, UiTheme.Heading, true, UiTheme.Text, 0f, 44f);
            songInfo = Line(kit, left, UiTheme.Small, false, UiTheme.TextDim, 46f, 30f);
            grade = Line(kit, left, 220f, true, UiTheme.Text, 90f, 230f);
            tag = Line(kit, left, UiTheme.Small, true, UiTheme.Accent, 318f, 30f);
            accuracy = Line(kit, left, UiTheme.Display, true, UiTheme.Text, 350f, 84f);
            score = Line(kit, left, UiTheme.Heading, false, UiTheme.TextDim, 436f, 42f);
            combo = Line(kit, left, UiTheme.Small, false, UiTheme.TextDim, 482f, 30f);

            for (int i = 0; i < counts.Length; i++)
            {
                Control column = UiKit.NewRect("Count", left);
                UiLayout.Place(column, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(i * ColumnWidth, -548f), new Vector2(ColumnWidth, 76f));
                counts[i] = kit.NewText("Value", column, UiTheme.Heading, true, TextAlign.TopLeft, RhythmTheme.Judgement((Judgement)i));
                UiLayout.Row(counts[i], 0f, 40f);
                Label name = kit.NewText("Name", column, UiTheme.Tiny, false, TextAlign.TopLeft, UiTheme.TextDim);
                UiLayout.Row(name, 42f, 26f);
                name.Text = RhythmTheme.JudgementLabel((Judgement)i);
            }

            graph = UiKit.NewRect("Graph", root);
            UiLayout.Place(graph, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-UiTheme.Margin, 40f), new Vector2(GraphWidth, GraphHeight));
            for (int i = 0; i <= GridLines; i++)
            {
                TextureRect line = kit.NewSolid("Grid", graph, i == 0 ? UiTheme.Line : UiTheme.Fade(UiTheme.Text, 0.04f));
                UiLayout.Place(line, new Vector2(0f, i / (float)GridLines), new Vector2(0f, 0.5f), Vector2.Zero, new Vector2(GraphWidth, 1f));
                scale[i] = kit.NewText("Scale", graph, UiTheme.Tiny, false, TextAlign.Right, UiTheme.TextDim);
                UiLayout.Place(scale[i], new Vector2(0f, i / (float)GridLines), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(60f, 24f));
            }
            levelLine = LineGraph.Create(graph, 3f);
            bpmLine = LineGraph.Create(graph, 2f);
            peakDot = UiKit.NewImage("Peak", graph, kit.Sprites.Circle, UiTheme.Text);
            peakLabel = kit.NewText("PeakLabel", graph, UiTheme.Small, true, TextAlign.Bottom, UiTheme.Text);
            UiLayout.SetSize(peakLabel, new Vector2(120f, 28f));

            bpmLegend = kit.NewRichText("BpmLegend", graph, UiTheme.Small, true, TextAlign.BottomLeft, UiTheme.Text);
            UiLayout.Place(bpmLegend, new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(0f, 10f), new Vector2(360f, 30f));
            levelLegend = kit.NewRichText("LevelLegend", graph, UiTheme.Small, true, TextAlign.BottomRight, UiTheme.Text);
            UiLayout.Place(levelLegend, Vector2.One, new Vector2(1f, 0f), new Vector2(0f, 10f), new Vector2(360f, 30f));
            summary = kit.NewRichText("Summary", graph, UiTheme.Small, false, TextAlign.TopLeft, UiTheme.TextDim);
            UiLayout.Place(summary, Vector2.Zero, new Vector2(0f, 1f), new Vector2(0f, -14f), new Vector2(GraphWidth, 30f));

            root.Visible = false;
        }

        public void SetVisible(bool visible)
        {
            root.Visible = visible;
        }

        public void Show(RunResult result, bool isNewBest)
        {
            songTitle.Text = result.Song.Title;
            songInfo.Text = FormattableString.Invariant($"Base {result.BaseLevel:0.0}      Scaling {result.Scaling:0.0}");
            grade.Text = GradeCalculator.Label(result.Grade);
            grade.SelfModulate = RhythmTheme.Grade(result.Grade);
            tag.Text = TagText(result.Failed, isNewBest);
            tag.SelfModulate = result.Failed ? UiTheme.Danger : UiTheme.Accent;
            accuracy.Text = (result.Accuracy * 100d).ToString("0.00", CultureInfo.InvariantCulture) + "%";
            score.Text = result.Score.ToString("N0", CultureInfo.InvariantCulture);
            combo.Text = FormattableString.Invariant($"Max combo {result.MaxCombo}");
            for (int i = 0; i < counts.Length; i++)
                counts[i].Text = result.Count((Judgement)i).ToString(CultureInfo.InvariantCulture);

            DrawGraph(result);
            root.Visible = true;
        }

        private static string TagText(bool failed, bool isNewBest)
        {
            if (failed)
                return "Flatline";
            return isNewBest ? "New best" : string.Empty;
        }

        private static Label Line(UiKit kit, Control parent, float size, bool bold, Color color, float top, float height)
        {
            Label text = kit.NewText("Line", parent, size, bold, TextAlign.BottomLeft, color);
            UiLayout.Row(text, top, height);
            return text;
        }

        private void DrawScale(bool visible, float low, float high)
        {
            for (int i = 0; i <= GridLines; i++)
            {
                scale[i].Visible = visible;
                scale[i].Text = FormattableString.Invariant($"{low + ((high - low) * i / GridLines):0}");
            }
        }

        private void DrawPeak(Vector2? point, float bpm)
        {
            peakDot.Visible = point.HasValue;
            peakLabel.Visible = point.HasValue;
            if (!point.HasValue)
                return;

            Vector2 position = point.Value * new Vector2(GraphWidth, GraphHeight);
            UiLayout.Place(peakDot, Vector2.Zero, new Vector2(0.5f, 0.5f), position, Vector2.One * PeakSize);
            float labelX = Mathf.Clamp(position.X, UiLayout.GetSize(peakLabel).X / 2f, GraphWidth - (UiLayout.GetSize(peakLabel).X / 2f));
            UiLayout.Place(peakLabel, Vector2.Zero, new Vector2(0.5f, 0f), new Vector2(labelX, position.Y + 10f), UiLayout.GetSize(peakLabel));
            peakLabel.Text = FormattableString.Invariant($"Peak {bpm:0}");
        }

        private void DrawGraph(RunResult result)
        {
            IReadOnlyList<float> levels = result.LevelSeries;
            IReadOnlyList<float> bpms = result.BpmSeries;
            int count = Math.Max(2, levels.Count);
            float peakLevel = DifficultySettings.MinLevel;
            foreach (float level in levels)
                peakLevel = Math.Max(peakLevel, level);

            points.Clear();
            for (int i = 0; i < levels.Count; i++)
                points.Add(new Vector2(i / (float)(count - 1), (levels[i] - DifficultySettings.MinLevel) / (DifficultySettings.MaxLevel - DifficultySettings.MinLevel)));
            levelLine.SetPoints(points, UiTheme.Fade(RhythmTheme.Level(peakLevel), 0.9f));
            levelLegend.Text = $"[color=#{UiTheme.Hex(RhythmTheme.Level(peakLevel))}]Level[/color]";

            float low = result.RestingBpm;
            int peakIndex = -1;
            for (int i = 0; i < bpms.Count; i++)
            {
                if (float.IsNaN(bpms[i]))
                    continue;
                low = Math.Min(low, bpms[i]);
                if (peakIndex < 0 || bpms[i] > bpms[peakIndex])
                    peakIndex = i;
            }

            float high = Math.Max(result.PeakBpm, low + MinBpmRange);
            points.Clear();
            for (int i = 0; i < bpms.Count; i++)
                points.Add(new Vector2(i / (float)(count - 1), float.IsNaN(bpms[i]) ? float.NaN : Mathf.Clamp((bpms[i] - low) / (high - low), 0f, 1f)));
            bpmLine.SetPoints(points, UiTheme.Text);
            DrawScale(result.HasHeartRate, low, high);
            DrawPeak(peakIndex >= 0 && result.HasHeartRate ? points[peakIndex] : null, peakIndex >= 0 ? bpms[peakIndex] : 0f);

            bpmLegend.Text = result.HasHeartRate ? "Heart rate" : "Heart rate  [color=#5C6B6B]no reading[/color]";
            summary.Text = result.HasHeartRate
                ? FormattableString.Invariant($"Resting [b]{result.RestingBpm:0}[/b]      Average [b]{result.AverageBpm:0}[/b]      Peak [b]{result.PeakBpm:0}[/b]")
                : FormattableString.Invariant($"Resting [b]{result.RestingBpm:0}[/b]");
        }
    }
}
