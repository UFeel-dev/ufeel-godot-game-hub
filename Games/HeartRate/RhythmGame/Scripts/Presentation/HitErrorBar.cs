using System.Collections.Generic;
using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class HitErrorBar
    {
        private const float Width = 260f;
        private const float Height = 22f;
        private const float BandHeight = 4f;
        private const float TickWidth = 2f;
        private const float TickLife = 2.5f;
        private const int TickCount = 24;
        private const int AverageWindow = 12;
        private const float MarkerSize = 10f;
        private const float AverageSpeed = 10f;

        private readonly List<TextureRect> ticks = new(TickCount);
        private readonly float[] ages = new float[TickCount];
        private readonly double[] recent = new double[AverageWindow];
        private readonly Control marker;

        private int nextTick;
        private int recentCount;
        private int recentCursor;
        private float markerX;

        public HitErrorBar(UiKit kit, Node parent)
        {
            Root = UiKit.NewRect("TimingBar", parent);
            UiLayout.SetSize(Root, new Vector2(Width, Height));

            Band(kit, HitWindows.Meh, Judgement.Meh);
            Band(kit, HitWindows.Good, Judgement.Good);
            Band(kit, HitWindows.Great, Judgement.Great);
            Band(kit, HitWindows.Perfect, Judgement.Perfect);

            TextureRect center = kit.NewSolid("Center", Root, UiTheme.Text);
            UiLayout.Place(center, new Vector2(0.5f, 0.5f), Vector2.Zero, new Vector2(2f, Height));

            for (int i = 0; i < TickCount; i++)
            {
                TextureRect tick = kit.NewSolid("Tick", Root, UiTheme.Clear);
                UiLayout.Place(tick, new Vector2(0.5f, 0.5f), Vector2.Zero, new Vector2(TickWidth, Height - 6f));
                ticks.Add(tick);
                ages[i] = TickLife;
            }

            marker = UiKit.NewImage("Average", Root, kit.Sprites.Triangle, UiTheme.Text);
            UiLayout.Place(marker, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 3f), Vector2.One * MarkerSize);
            UiLayout.SetRotation(marker, 180f);
        }

        public Control Root { get; }

        public static float Position(double offset)
        {
            return (float)(offset / HitWindows.Meh) * (Width / 2f);
        }

        public void Add(double offset, Judgement judgement)
        {
            if (judgement == Judgement.Miss)
                return;

            TextureRect tick = ticks[nextTick];
            UiLayout.SetPosition(tick, new Vector2(Mathf.Clamp(Position(offset), -Width / 2f, Width / 2f), 0f));
            tick.SelfModulate = RhythmTheme.Judgement(judgement);
            ages[nextTick] = 0f;
            nextTick = (nextTick + 1) % TickCount;

            recent[recentCursor] = offset;
            recentCursor = (recentCursor + 1) % AverageWindow;
            recentCount = Mathf.Min(recentCount + 1, AverageWindow);
        }

        public void Clear()
        {
            for (int i = 0; i < TickCount; i++)
            {
                ages[i] = TickLife;
                ticks[i].SelfModulate = UiTheme.Clear;
            }
            recentCount = 0;
            markerX = 0f;
        }

        public void Tick(float deltaTime)
        {
            for (int i = 0; i < TickCount; i++)
            {
                if (ages[i] >= TickLife)
                    continue;

                ages[i] += deltaTime;
                Color color = ticks[i].SelfModulate;
                ticks[i].SelfModulate = UiTheme.Fade(color, Mathf.Clamp(1f - (ages[i] / TickLife), 0f, 1f));
            }

            double sum = 0d;
            for (int i = 0; i < recentCount; i++)
                sum += recent[i];
            float target = recentCount > 0 ? Position(sum / recentCount) : 0f;
            markerX = Mathf.Lerp(markerX, target, 1f - Mathf.Exp(-AverageSpeed * deltaTime));
            UiLayout.SetPosition(marker, new Vector2(markerX, 3f));
        }

        private void Band(UiKit kit, double window, Judgement judgement)
        {
            TextureRect band = kit.NewSolid("Band", Root, UiTheme.Fade(RhythmTheme.Judgement(judgement), 0.35f));
            UiLayout.Place(band, new Vector2(0.5f, 0.5f), Vector2.Zero, new Vector2(Position(window) * 2f, BandHeight));
        }
    }
}
