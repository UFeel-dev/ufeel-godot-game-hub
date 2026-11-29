using System;
using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class SongSelectView
    {
        private const int VisibleRows = 8;
        private const float RowHeight = 76f;
        private const float ListWidth = 560f;
        private const float PanelWidth = 600f;
        private const float GraphTop = 300f;
        private const float GraphHeight = 170f;
        private const float DensityGap = 18f;
        private const float DensityHeight = 44f;
        private const float MarkerSize = 14f;

        private readonly Control root;
        private readonly Label songTitle;
        private readonly Label artist;
        private readonly Label meta;
        private readonly RichTextLabel best;
        private readonly Control graph;
        private readonly LineGraph curve;
        private readonly TextureRect marker;
        private readonly Control markerLine;
        private readonly Label markerLabel;
        private readonly Label restingLabel;
        private readonly Label peakLabel;
        private readonly DensityStrip density;
        private readonly HeartView heart;
        private readonly List<Vector2> points = new(3);

        public SongSelectView(UiKit kit, Node parent)
        {
            root = UiKit.NewRect("SongSelect", parent);
            UiLayout.Stretch(root);

            Control listArea = UiKit.NewRect("Songs", root);
            UiLayout.Place(listArea, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(UiTheme.Margin, 20f), new Vector2(ListWidth, VisibleRows * RowHeight));
            List = new MenuList(kit, listArea, VisibleRows, RowHeight, UiTheme.Heading) { PlaysSounds = false };

            Control panel = UiKit.NewRect("Details", root);
            UiLayout.Place(panel, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-UiTheme.Margin, 30f), new Vector2(PanelWidth, 640f));

            songTitle = kit.NewText("Title", panel, UiTheme.Title, true, TextAlign.BottomLeft, UiTheme.Text);
            songTitle.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            UiLayout.Row(songTitle, 0f, 56f);
            artist = kit.NewText("Artist", panel, UiTheme.Body, false, TextAlign.TopLeft, UiTheme.TextDim);
            UiLayout.Row(artist, 60f, 34f);
            meta = kit.NewText("Meta", panel, UiTheme.Small, false, TextAlign.TopLeft, UiTheme.TextDim);
            UiLayout.Row(meta, 98f, 28f);

            BaseSlider = new SliderView(kit, panel, "Base", 170f, PanelWidth);
            ScalingSlider = new SliderView(kit, panel, "Scaling", 222f, PanelWidth);

            graph = UiKit.NewRect("Curve", panel);
            UiLayout.Place(graph, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -GraphTop), new Vector2(PanelWidth, GraphHeight));
            for (int i = 0; i <= 3; i++)
            {
                TextureRect line = kit.NewSolid("Grid", graph, i == 0 ? UiTheme.Line : UiTheme.Fade(UiTheme.Text, 0.04f));
                UiLayout.Place(line, new Vector2(0f, i / 3f), new Vector2(0f, 0.5f), Vector2.Zero, new Vector2(PanelWidth, 1f));
            }
            curve = LineGraph.Create(graph, 3f);
            markerLine = kit.NewSolid("MarkerLine", graph, UiTheme.Fade(UiTheme.Text, 0.12f));
            marker = UiKit.NewImage("Marker", graph, kit.Sprites.Circle, UiTheme.Text);
            markerLabel = kit.NewText("MarkerLabel", graph, UiTheme.Small, true, TextAlign.Bottom, UiTheme.Text);
            UiLayout.SetSize(markerLabel, new Vector2(80f, 28f));
            restingLabel = AxisLabel(kit, TextAlign.TopLeft, new Vector2(0f, 0f), new Vector2(0f, 1f));
            peakLabel = AxisLabel(kit, TextAlign.TopRight, new Vector2(1f, 0f), new Vector2(1f, 1f));

            Control densityArea = UiKit.NewRect("Density", panel);
            UiLayout.Place(densityArea, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -(GraphTop + GraphHeight + 34f + DensityGap)), new Vector2(PanelWidth, DensityHeight));
            density = new DensityStrip(kit, densityArea);

            best = kit.NewRichText("Best", panel, UiTheme.Body, false, TextAlign.TopLeft, UiTheme.Text);
            UiLayout.Row(best, GraphTop + GraphHeight + 34f + DensityGap + DensityHeight + 26f, 34f);

            heart = new HeartView(kit, root, false);
            UiLayout.Place(heart.Root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-UiTheme.Margin, 40f), UiLayout.GetSize(heart.Root));

            root.Visible = false;
        }

        public MenuList List { get; }

        public SliderView BaseSlider { get; }

        public SliderView ScalingSlider { get; }

        public void SetVisible(bool visible)
        {
            root.Visible = visible;
        }

        public void ShowEmpty()
        {
            songTitle.Text = "No songs";
            artist.Text = string.Empty;
            meta.Text = string.Empty;
            best.Text = string.Empty;
        }

        public void ShowSong(RhythmSong song, SongRecord record, double bpm)
        {
            songTitle.Text = song.Title;
            artist.Text = song.Artist;
            float length = (float)(song.Clip?.GetLength() ?? 0d);
            meta.Text = FormattableString.Invariant($"{(int)length / 60}:{(int)length % 60:00}      {bpm:0} BPM");

            if (!record.HasRecord)
            {
                best.Text = string.Empty;
                return;
            }

            string grade = $"[color=#{UiTheme.Hex(RhythmTheme.Grade(record.Grade))}][b]{GradeCalculator.Label(record.Grade)}[/b][/color]";
            best.Text = FormattableString.Invariant($"Best   {grade}   {record.Accuracy * 100f:0.00}%   [color=#{UiTheme.Hex(UiTheme.TextDim)}]{record.Score:N0}   at {record.Base:0.0} / {record.Scaling:0.0}[/color]");
        }

        public void SetDifficulty(float baseLevel, float scaling, float restingBpm, float exertion, bool hasLiveRate)
        {
            const float span = DifficultySettings.MaxLevel - DifficultySettings.MinLevel;
            float top = DifficultySettings.Level(baseLevel, scaling, 1f);
            BaseSlider.Set((baseLevel - DifficultySettings.BaseMin) / (DifficultySettings.BaseMax - DifficultySettings.BaseMin), FormattableString.Invariant($"{baseLevel:0.0}"), RhythmTheme.Level(baseLevel));
            ScalingSlider.Set((scaling - DifficultySettings.ScalingMin) / (DifficultySettings.ScalingMax - DifficultySettings.ScalingMin), FormattableString.Invariant($"{scaling:0.0}"), RhythmTheme.Level(top));

            points.Clear();
            points.Add(new Vector2(0f, (baseLevel - DifficultySettings.MinLevel) / span));
            if (scaling > 0f && baseLevel + scaling > DifficultySettings.MaxLevel)
                points.Add(new Vector2((DifficultySettings.MaxLevel - baseLevel) / scaling, 1f));
            points.Add(new Vector2(1f, (top - DifficultySettings.MinLevel) / span));
            curve.SetPoints(points, RhythmTheme.Level(top));

            restingLabel.Text = FormattableString.Invariant($"{restingBpm:0}");
            peakLabel.Text = FormattableString.Invariant($"{restingBpm + DifficultySettings.HeartRateSpan:0} BPM");

            float level = DifficultySettings.Level(baseLevel, scaling, exertion);
            Vector2 position = new(exertion * PanelWidth, (level - DifficultySettings.MinLevel) / span * GraphHeight);
            UiLayout.Place(marker, Vector2.Zero, new Vector2(0.5f, 0.5f), position, Vector2.One * MarkerSize);
            UiLayout.Place(markerLine, Vector2.Zero, new Vector2(0.5f, 0f), new Vector2(position.X, 0f), new Vector2(1f, GraphHeight));
            UiLayout.Place(markerLabel, Vector2.Zero, new Vector2(0.5f, 0f), position + new Vector2(0f, 12f), UiLayout.GetSize(markerLabel));
            markerLabel.Text = FormattableString.Invariant($"{level:0.0}");
            markerLabel.SelfModulate = hasLiveRate ? RhythmTheme.Level(level) : UiTheme.TextDim;
            marker.SelfModulate = hasLiveRate ? UiTheme.Text : UiTheme.TextDim;
        }

        public void SetDensity(ChartSet? set, float baseLevel, float scaling, float progress)
        {
            if (set == null)
            {
                density.SetProgress(progress);
                return;
            }

            float top = DifficultySettings.Level(baseLevel, scaling, 1f);
            density.Set(set, baseLevel, top, RhythmTheme.Level(top));
        }

        public void TickHeart(float deltaTime, HeartRateMonitor monitor, float restingBpm)
        {
            string caption = FormattableString.Invariant($"Resting {restingBpm:0}");
            heart.Tick(deltaTime, monitor.SmoothedBpm, monitor.HasReading, monitor.Pulse, UiTheme.Accent, caption, false);
        }

        public void Tick(float deltaTime)
        {
            List.Tick(deltaTime);
            BaseSlider.Tick(deltaTime);
            ScalingSlider.Tick(deltaTime);
        }

        private Label AxisLabel(UiKit kit, TextAlign alignment, Vector2 anchor, Vector2 pivot)
        {
            Label label = kit.NewText("Axis", graph, UiTheme.Tiny, false, alignment, UiTheme.TextDim);
            UiLayout.Place(label, anchor, pivot, new Vector2(0f, -8f), new Vector2(200f, 24f));
            return label;
        }
    }
}
