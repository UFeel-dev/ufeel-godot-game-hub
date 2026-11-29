using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class EcgTrace
    {
        private const int SegmentCount = 96;
        private const int GapSegments = 6;
        private const float SweepSeconds = 2.4f;
        private const float Thickness = 3f;
        private const float Amplitude = 0.42f;

        private readonly TextureRect[] segments = new TextureRect[SegmentCount];
        private readonly Vector2 size;

        private float pending;
        private float phase;
        private float lastValue;
        private int cursor;
        private Color color = UiTheme.Clear;

        public EcgTrace(Control area, SpriteLibrary sprites)
        {
            size = UiLayout.GetSize(area);
            for (int i = 0; i < SegmentCount; i++)
            {
                segments[i] = UiKit.NewImage("Segment", area, sprites.Solid, UiTheme.Clear);
                UiLayout.SetAnchors(segments[i], Vector2.Zero, Vector2.Zero);
                UiLayout.SetPivot(segments[i], new Vector2(0f, 0.5f));
                segments[i].Visible = false;
            }
        }

        public void SetColor(Color tint)
        {
            if (tint == color)
                return;

            color = tint;
            foreach (TextureRect segment in segments)
                segment.SelfModulate = tint;
        }

        public void Advance(float deltaTime, float bpm, bool flat)
        {
            const float segmentSeconds = SweepSeconds / SegmentCount;
            pending += deltaTime;
            while (pending >= segmentSeconds)
            {
                pending -= segmentSeconds;
                phase += segmentSeconds * bpm / 60f;
                phase -= Mathf.Floor(phase);
                float value = flat ? 0f : Waveform(phase);
                Draw(cursor, lastValue, value);
                lastValue = value;
                cursor = (cursor + 1) % SegmentCount;
            }
        }

        private static float Waveform(float t)
        {
            return Bump(t, 0.12f, 0.025f, 0.12f)
                + Bump(t, 0.22f, 0.008f, -0.15f)
                + Bump(t, 0.25f, 0.012f, 1f)
                + Bump(t, 0.29f, 0.012f, -0.3f)
                + Bump(t, 0.48f, 0.045f, 0.25f);
        }

        private static float Bump(float t, float center, float width, float height)
        {
            float distance = (t - center) / width;
            return height * Mathf.Exp(-distance * distance);
        }

        private void Draw(int index, float from, float to)
        {
            float step = size.X / SegmentCount;
            Vector2 start = new(index * step, (size.Y / 2f) + (from * Amplitude * size.Y));
            Vector2 end = new((index + 1) * step, (size.Y / 2f) + (to * Amplitude * size.Y));
            Vector2 delta = end - start;

            TextureRect segment = segments[index];
            UiLayout.SetPosition(segment, start);
            UiLayout.SetSize(segment, new Vector2(delta.Length() + 1f, Thickness));
            UiLayout.SetRotation(segment, Mathf.RadToDeg(Mathf.Atan2(delta.Y, delta.X)));
            segment.Visible = true;

            for (int gap = 1; gap <= GapSegments; gap++)
                segments[(index + gap) % SegmentCount].Visible = false;
        }
    }
}
