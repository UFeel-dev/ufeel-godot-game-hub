using System.Globalization;
using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class HeartView
    {
        private const float IconSize = 34f;
        private const float PulseScale = 0.22f;
        private const float TraceWidth = 240f;
        private const float TraceHeight = 48f;
        private const float FallbackBpm = 60f;

        private readonly TextureRect icon;
        private readonly Label bpm;
        private readonly RichTextLabel caption;
        private readonly EcgTrace? trace;

        private int shownBpm = -1;
        private bool shownReading = true;

        public HeartView(UiKit kit, Node parent, bool withTrace)
        {
            Root = UiKit.NewRect("Heart", parent);
            UiLayout.SetSize(Root, new Vector2(TraceWidth, withTrace ? 140f : 80f));

            icon = UiKit.NewImage("Icon", Root, kit.Sprites.Heart, UiTheme.Accent);
            UiLayout.Place(icon, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(IconSize / 2f, -24f), Vector2.One * IconSize);
            bpm = kit.NewText("Bpm", Root, 40f, true, TextAlign.Left, UiTheme.Text);
            UiLayout.Place(bpm, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(IconSize + 14f, -24f), new Vector2(160f, 48f));
            caption = kit.NewRichText("Caption", Root, UiTheme.Small, false, TextAlign.Left, UiTheme.TextDim);
            UiLayout.Place(caption, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(0f, -64f), new Vector2(TraceWidth, 28f));

            if (!withTrace)
                return;

            Control traceArea = UiKit.NewRect("Trace", Root);
            UiLayout.Place(traceArea, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -88f), new Vector2(TraceWidth, TraceHeight));
            trace = new EcgTrace(traceArea, kit.Sprites);
        }

        public Control Root { get; }

        public void Tick(float deltaTime, float value, bool hasReading, float pulse, Color color, string captionText, bool flat)
        {
            int rounded = Mathf.RoundToInt(value);
            if (hasReading != shownReading || (hasReading && rounded != shownBpm))
            {
                shownReading = hasReading;
                shownBpm = rounded;
                bpm.Text = hasReading ? rounded.ToString(CultureInfo.InvariantCulture) : "--";
            }

            if (caption.Text != captionText)
                caption.Text = captionText;

            icon.SelfModulate = flat ? UiTheme.Danger : color;
            icon.Scale = Vector2.One * (1f + (PulseScale * (flat ? 0f : pulse)));
            if (trace == null)
                return;

            trace.SetColor(flat ? UiTheme.Danger : color);
            trace.Advance(deltaTime, hasReading ? value : FallbackBpm, flat);
        }
    }
}
