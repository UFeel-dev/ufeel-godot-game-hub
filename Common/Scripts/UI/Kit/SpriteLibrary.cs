using System;
using Godot;

namespace GameHub.Common
{
    public sealed class SpriteLibrary
    {
        public const float PillBorder = 31f;

        private const int AtlasSize = 1024;
        private const int PillSize = 64;
        private const float ArrowRounding = 6f;
        private const float OutlineThickness = 9f;
        private const int Supersample = 4;

        private static readonly Rect2I VignetteArea = new(0, 0, 256, 256);
        private static readonly Rect2I CircleArea = new(264, 0, 128, 128);
        private static readonly Rect2I RingArea = new(264, 136, 128, 128);
        private static readonly Rect2I GlowArea = new(264, 272, 128, 128);
        private static readonly Rect2I PillArea = new(400, 0, PillSize, PillSize);
        private static readonly Rect2I FadeArea = new(400, 72, 16, 64);
        private static readonly Rect2I SolidArea = new(424, 72, 8, 8);
        private static readonly Rect2I HeartArea = new(400, 144, 64, 64);
        private static readonly Rect2I TriangleArea = new(400, 216, 32, 32);
        private static readonly Rect2I ArrowArea = new(0, 264, 128, 128);
        private static readonly Rect2I ArrowOutlineArea = new(136, 264, 128, 128);
        private static readonly Rect2I ChevronArea = new(400, 264, 64, 64);
        private static readonly Rect2I PlayArea = new(400, 336, 64, 64);
        private static readonly Rect2I ResetArea = new(0, 400, 64, 64);
        private static readonly Rect2I CheckedArea = new(72, 400, 64, 64);
        private static readonly Rect2I UncheckedArea = new(144, 400, 64, 64);
        private static readonly Rect2I LockArea = new(216, 400, 64, 64);
        private static readonly Rect2I HexagonArea = new(288, 400, 64, 64);
        private static readonly Rect2I DoorArea = new(360, 400, 64, 64);
        private static readonly Rect2I BulbArea = new(0, 480, 96, 96);
        private static readonly Rect2I BulbLitArea = new(104, 480, 96, 96);
        private static readonly Rect2I RadioArea = new(208, 480, 96, 96);
        private static readonly Rect2I WindowArea = new(312, 480, 96, 96);
        private static readonly Rect2I ScreenArea = new(416, 480, 96, 96);
        private static readonly Rect2I MicrophoneArea = new(520, 480, 96, 96);

        private static readonly Vector2[] ArrowShape =
        {
            new(64f, 114f), new(114f, 64f), new(83f, 64f), new(83f, 16f), new(45f, 16f), new(45f, 64f), new(14f, 64f),
        };

        private readonly ImageTexture atlas;

        public SpriteLibrary()
        {
            byte[] pixels = new byte[AtlasSize * AtlasSize * 4];
            Paint(pixels, VignetteArea, VignetteAlpha);
            Paint(pixels, CircleArea, CircleAlpha);
            Paint(pixels, RingArea, RingAlpha);
            Paint(pixels, GlowArea, GlowAlpha);
            Paint(pixels, PillArea, CircleAlpha);
            Paint(pixels, FadeArea, FadeAlpha);
            Paint(pixels, SolidArea, (_, _, _) => 1f);
            PaintShape(pixels, HeartArea, InHeart);
            PaintShape(pixels, TriangleArea, InTriangle);
            PaintArrow(pixels, ArrowArea, 0f);
            PaintArrow(pixels, ArrowOutlineArea, OutlineThickness);
            PaintShape(pixels, ChevronArea, InChevron);
            PaintShape(pixels, PlayArea, InPlay);
            PaintShape(pixels, ResetArea, InReset);
            PaintShape(pixels, CheckedArea, InChecked);
            PaintShape(pixels, UncheckedArea, InUnchecked);
            PaintShape(pixels, LockArea, InLock);
            PaintShape(pixels, HexagonArea, InHexagon);
            PaintShape(pixels, DoorArea, InDoor);
            PaintShape(pixels, BulbArea, UiShapes.InBulb);
            PaintShape(pixels, BulbLitArea, UiShapes.InBulbLit);
            PaintShape(pixels, RadioArea, UiShapes.InRadio);
            PaintShape(pixels, WindowArea, UiShapes.InWindow);
            PaintShape(pixels, ScreenArea, UiShapes.InScreen);
            PaintShape(pixels, MicrophoneArea, UiShapes.InMicrophone);

            atlas = ImageTexture.CreateFromImage(Image.CreateFromData(AtlasSize, AtlasSize, false, Image.Format.Rgba8, pixels));

            Vignette = Create(VignetteArea);
            Circle = Create(CircleArea);
            Ring = Create(RingArea);
            Glow = Create(GlowArea);
            Pill = Create(PillArea);
            Fade = Create(FadeArea);
            Solid = Create(new Rect2I(SolidArea.Position.X + 2, SolidArea.Position.Y + 2, SolidArea.Size.X - 4, SolidArea.Size.Y - 4));
            Heart = Create(HeartArea);
            Triangle = Create(TriangleArea);
            Arrow = Create(ArrowArea);
            ArrowOutline = Create(ArrowOutlineArea);
            Chevron = Create(ChevronArea);
            Play = Create(PlayArea);
            Reset = Create(ResetArea);
            Checked = Create(CheckedArea);
            Unchecked = Create(UncheckedArea);
            Lock = Create(LockArea);
            Hexagon = Create(HexagonArea);
            Door = Create(DoorArea);
            Bulb = Create(BulbArea);
            BulbLit = Create(BulbLitArea);
            Radio = Create(RadioArea);
            Window = Create(WindowArea);
            Screen = Create(ScreenArea);
            Microphone = Create(MicrophoneArea);
        }

        public Texture2D Vignette { get; }

        public Texture2D Circle { get; }

        public Texture2D Ring { get; }

        public Texture2D Glow { get; }

        public Texture2D Pill { get; }

        public Texture2D Fade { get; }

        public Texture2D Solid { get; }

        public Texture2D Heart { get; }

        public Texture2D Triangle { get; }

        public Texture2D Arrow { get; }

        public Texture2D ArrowOutline { get; }

        public Texture2D Chevron { get; }

        public Texture2D Play { get; }

        public Texture2D Reset { get; }

        public Texture2D Checked { get; }

        public Texture2D Unchecked { get; }

        public Texture2D Lock { get; }

        public Texture2D Hexagon { get; }

        public Texture2D Door { get; }

        public Texture2D Bulb { get; }

        public Texture2D BulbLit { get; }

        public Texture2D Radio { get; }

        public Texture2D Window { get; }

        public Texture2D Screen { get; }

        public Texture2D Microphone { get; }

        public Texture2D? Icon(UiIcon icon) => icon switch
        {
            UiIcon.Circle => Circle,
            UiIcon.Ring => Ring,
            UiIcon.Heart => Heart,
            UiIcon.Triangle => Triangle,
            UiIcon.Arrow => Arrow,
            UiIcon.Chevron => Chevron,
            UiIcon.Play => Play,
            UiIcon.Reset => Reset,
            UiIcon.Checked => Checked,
            UiIcon.Unchecked => Unchecked,
            UiIcon.Lock => Lock,
            UiIcon.Hexagon => Hexagon,
            UiIcon.Door => Door,
            UiIcon.Bulb => Bulb,
            UiIcon.BulbLit => BulbLit,
            UiIcon.Radio => Radio,
            UiIcon.Window => Window,
            UiIcon.Screen => Screen,
            UiIcon.Microphone => Microphone,
            UiIcon.Vignette => Vignette,
            UiIcon.Glow => Glow,
            UiIcon.Pill => Pill,
            UiIcon.Fade => Fade,
            UiIcon.ArrowOutline => ArrowOutline,
            _ => null,
        };

        private static void Write(byte[] pixels, Rect2I area, int x, int y, float alpha)
        {
            int row = AtlasSize - 1 - (area.Position.Y + y);
            int index = ((row * AtlasSize) + area.Position.X + x) * 4;
            pixels[index] = 255;
            pixels[index + 1] = 255;
            pixels[index + 2] = 255;
            pixels[index + 3] = (byte)Mathf.RoundToInt(Mathf.Clamp(alpha, 0f, 1f) * 255f);
        }

        private static void Paint(byte[] pixels, Rect2I area, Func<float, float, float, float> alpha)
        {
            float radius = Mathf.Min(area.Size.X, area.Size.Y) / 2f;
            for (int y = 0; y < area.Size.Y; y++)
            {
                for (int x = 0; x < area.Size.X; x++)
                {
                    float dx = x + 0.5f - (area.Size.X / 2f);
                    float dy = y + 0.5f - (area.Size.Y / 2f);
                    Write(pixels, area, x, y, alpha(Mathf.Sqrt((dx * dx) + (dy * dy)), radius, (y + 0.5f) / area.Size.Y));
                }
            }
        }

        private static void PaintShape(byte[] pixels, Rect2I area, Func<float, float, bool> inside)
        {
            for (int y = 0; y < area.Size.Y; y++)
            {
                for (int x = 0; x < area.Size.X; x++)
                {
                    int covered = 0;
                    for (int sy = 0; sy < Supersample; sy++)
                    {
                        for (int sx = 0; sx < Supersample; sx++)
                        {
                            float u = (x + ((sx + 0.5f) / Supersample)) / area.Size.X;
                            float v = (y + ((sy + 0.5f) / Supersample)) / area.Size.Y;
                            if (inside(u, v))
                                covered++;
                        }
                    }

                    Write(pixels, area, x, y, covered * 255 / (Supersample * Supersample) / 255f);
                }
            }
        }

        private static void PaintArrow(byte[] pixels, Rect2I area, float outline)
        {
            for (int y = 0; y < area.Size.Y; y++)
            {
                for (int x = 0; x < area.Size.X; x++)
                {
                    float distance = PolygonDistance(new Vector2(x + 0.5f, y + 0.5f), ArrowShape) - ArrowRounding;
                    float value = Mathf.Clamp(0.5f - distance, 0f, 1f);
                    if (outline > 0f)
                        value *= Mathf.Clamp(distance + outline + 0.5f, 0f, 1f);
                    Write(pixels, area, x, y, value);
                }
            }
        }

        private static float PolygonDistance(Vector2 point, Vector2[] vertices)
        {
            float distance = (point - vertices[0]).LengthSquared();
            bool inside = false;
            int previous = vertices.Length - 1;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector2 edge = vertices[previous] - vertices[i];
                Vector2 offset = point - vertices[i];
                Vector2 closest = offset - (edge * Mathf.Clamp(offset.Dot(edge) / edge.Dot(edge), 0f, 1f));
                distance = Mathf.Min(distance, closest.LengthSquared());
                bool above = point.Y >= vertices[i].Y;
                bool below = point.Y < vertices[previous].Y;
                bool left = edge.X * offset.Y > edge.Y * offset.X;
                if (above == below && below == left)
                    inside = !inside;
                previous = i;
            }
            return (inside ? -1f : 1f) * Mathf.Sqrt(distance);
        }

        private static bool InHeart(float u, float v)
        {
            float x = (u - 0.5f) * 2.6f;
            float y = ((v - 0.5f) * 2.6f) + 0.15f;
            float a = (x * x) + (y * y) - 1f;
            return (a * a * a) - (x * x * y * y * y) <= 0f;
        }

        private static bool InTriangle(float u, float v)
        {
            float half = 0.4f * (1f - ((v - 0.15f) / 0.7f));
            return v >= 0.15f && v <= 0.85f && Mathf.Abs(u - 0.5f) <= half;
        }

        private static bool InChevron(float u, float v)
        {
            Vector2 point = new(u, v);
            return Mathf.Min(SegmentDistance(point, new Vector2(0.38f, 0.8f), new Vector2(0.62f, 0.5f)), SegmentDistance(point, new Vector2(0.62f, 0.5f), new Vector2(0.38f, 0.2f))) <= 0.055f;
        }

        private static bool InPlay(float u, float v)
        {
            return u >= 0.3f && Mathf.Abs(v - 0.5f) <= 0.3f * (0.8f - u) / 0.5f;
        }

        private static bool InHexagon(float u, float v)
        {
            const float radius = 0.44f;
            float dx = Mathf.Abs(u - 0.5f);
            float dy = Mathf.Abs(v - 0.5f);
            return dx <= radius * 0.866f && dy <= radius - (dx * 0.577f);
        }

        private static bool InDoor(float u, float v)
        {
            const float left = 0.2f;
            const float right = 0.8f;
            const float bottom = 0.06f;
            const float top = 0.94f;
            const float stroke = 0.08f;
            const float swing = 0.56f;
            bool inFrame = u >= left && u <= right && v >= bottom && v <= top;
            bool frame = inFrame && (u >= right - stroke || v <= bottom + stroke || v >= top - stroke);
            float t = (u - left) / (swing - left);
            bool panel = t >= 0f && t <= 1f && v >= Mathf.Lerp(bottom, 0.01f, t) && v <= Mathf.Lerp(top, 0.99f, t);
            float kx = u - 0.48f;
            float ky = v - 0.48f;
            bool knob = (kx * kx) + (ky * ky) <= 0.0016f;
            return (frame && u > swing + 0.04f) || (panel && !knob);
        }

        private static bool InReset(float u, float v)
        {
            float x = u - 0.5f;
            float y = v - 0.5f;
            float angle = Mathf.RadToDeg(Mathf.Atan2(y, x));
            bool onArc = Mathf.Abs(Mathf.Sqrt((x * x) + (y * y)) - 0.3f) <= 0.05f && (angle < 0f || angle > 70f);
            bool onHead = y >= -0.04f && Mathf.Abs(x - 0.3f) <= 0.14f * (0.2f - y) / 0.24f;
            return onArc || onHead;
        }

        private static bool InUnchecked(float u, float v)
        {
            float edge = Mathf.Max(Mathf.Abs(u - 0.5f), Mathf.Abs(v - 0.5f));
            return edge <= 0.34f && edge >= 0.27f;
        }

        private static bool InChecked(float u, float v)
        {
            Vector2 point = new(u, v);
            float tick = Mathf.Min(SegmentDistance(point, new Vector2(0.33f, 0.52f), new Vector2(0.45f, 0.38f)), SegmentDistance(point, new Vector2(0.45f, 0.38f), new Vector2(0.65f, 0.61f)));
            return InUnchecked(u, v) || tick <= 0.055f;
        }

        private static bool InLock(float u, float v)
        {
            float x = u - 0.5f;
            bool body = Mathf.Abs(x) <= 0.3f && v >= 0.1f && v <= 0.56f;
            bool keyhole = ((x * x) + ((v - 0.38f) * (v - 0.38f)) <= 0.0045f) || (Mathf.Abs(x) <= 0.03f && v >= 0.2f && v <= 0.38f);
            float ring = Mathf.Sqrt((x * x) + ((v - 0.62f) * (v - 0.62f)));
            bool shackle = (v >= 0.62f && Mathf.Abs(ring - 0.18f) <= 0.05f) || (v >= 0.5f && v < 0.62f && Mathf.Abs(Mathf.Abs(x) - 0.18f) <= 0.05f);
            return (body && !keyhole) || shackle;
        }

        private static float SegmentDistance(Vector2 point, Vector2 from, Vector2 to)
        {
            Vector2 edge = to - from;
            float t = Mathf.Clamp((point - from).Dot(edge) / edge.Dot(edge), 0f, 1f);
            return point.DistanceTo(from + (edge * t));
        }

        private static float CircleAlpha(float distance, float radius, float height)
        {
            return radius - 1f - distance + 0.5f;
        }

        private static float RingAlpha(float distance, float radius, float height)
        {
            const float thickness = 9f;
            float outer = radius - 1f;
            return Mathf.Clamp(outer - distance + 0.5f, 0f, 1f) * Mathf.Clamp(distance - (outer - thickness) + 0.5f, 0f, 1f);
        }

        private static float GlowAlpha(float distance, float radius, float height)
        {
            float normalized = distance / (radius - 2f);
            return Mathf.Exp(-normalized * normalized * 3.5f) * Mathf.Clamp((radius - distance) / 4f, 0f, 1f);
        }

        private static float VignetteAlpha(float distance, float radius, float height)
        {
            return Mathf.SmoothStep(0f, 1f, ((distance / radius) - 0.55f) / 0.85f);
        }

        private static float FadeAlpha(float distance, float radius, float height)
        {
            return 1f - height;
        }

        private AtlasTexture Create(Rect2I area)
        {
            return new AtlasTexture
            {
                Atlas = atlas,
                Region = new Rect2(area.Position.X, AtlasSize - area.Position.Y - area.Size.Y, area.Size.X, area.Size.Y),
            };
        }
    }
}
