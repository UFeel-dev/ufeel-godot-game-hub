using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class ReceptorView
    {
        private const float Size = 104f;
        private const float BeamHeight = 460f;
        private const float BeamWidth = 112f;
        private const float BurstSeconds = 0.2f;
        private const float BurstScale = 1.9f;
        private const float PulseScale = 0.06f;
        private const float PressSpeed = 30f;
        private const float ReleaseSpeed = 8f;

        private readonly Control root;
        private readonly TextureRect beam;
        private readonly TextureRect fill;
        private readonly TextureRect ring;
        private readonly TextureRect burst;
        private readonly Color color;
        private readonly int lane;

        private float press;
        private float burstTime;
        private Color burstColor;

        public ReceptorView(Node beamLayer, Node receptorLayer, SpriteLibrary sprites, int lane, float x, float y)
        {
            color = RhythmTheme.Lane(lane);
            this.lane = lane;

            beam = UiKit.NewImage("Beam", beamLayer, sprites.Fade, UiTheme.Clear);
            UiLayout.Place(beam, Vector2.Zero, new Vector2(0.5f, 0f), new Vector2(x, y), new Vector2(BeamWidth, BeamHeight));

            root = UiKit.NewRect("Receptor", receptorLayer);
            UiLayout.Place(root, Vector2.Zero, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(Size, Size));
            fill = UiKit.NewImage("Fill", root, sprites.Circle, UiTheme.Clear);
            UiLayout.Stretch(fill);
            ring = UiKit.NewImage("Ring", root, sprites.Ring, UiTheme.Fade(color, 0.55f));
            UiLayout.Stretch(ring);
            burst = UiKit.NewImage("Burst", root, sprites.Glow, UiTheme.Clear);
            UiLayout.Stretch(burst);
        }

        public void SetStyle(NoteStyle style, SpriteLibrary sprites)
        {
            bool arrows = style == NoteStyle.Arrows;
            fill.Texture = arrows ? sprites.Arrow : sprites.Circle;
            ring.Texture = arrows ? sprites.ArrowOutline : sprites.Ring;
            float angle = arrows ? NoteView.ArrowAngle(lane) : 0f;
            UiLayout.SetRotation(fill, angle);
            UiLayout.SetRotation(ring, angle);
        }

        public void Burst(Color tint)
        {
            burstColor = tint;
            burstTime = BurstSeconds;
        }

        public void Tick(float deltaTime, bool held, float pulse)
        {
            float target = held ? 1f : 0f;
            press = Mathf.MoveToward(press, target, deltaTime * (held ? PressSpeed : ReleaseSpeed));
            fill.SelfModulate = UiTheme.Fade(color, 0.28f * press);
            beam.SelfModulate = UiTheme.Fade(color, 0.22f * press);
            ring.SelfModulate = UiTheme.Fade(color.Lerp(Colors.White, press * 0.6f), 0.5f + (0.4f * Mathf.Max(press, pulse * 0.5f)));
            root.Scale = Vector2.One * (1f + (PulseScale * pulse) - (0.06f * press));

            burstTime = Mathf.Max(0f, burstTime - deltaTime);
            float progress = 1f - (burstTime / BurstSeconds);
            burst.SelfModulate = burstTime > 0f ? UiTheme.Fade(burstColor, 0.8f * (1f - progress)) : UiTheme.Clear;
            burst.Scale = Vector2.One * Mathf.Lerp(1f, BurstScale, progress);
        }
    }
}
