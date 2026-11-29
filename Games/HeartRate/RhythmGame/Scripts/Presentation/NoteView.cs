using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class NoteView
    {
        public const float HeadSize = 100f;

        private const float GlowSize = 160f;
        private const float BodyWidth = 64f;
        private const float TailSize = 58f;
        private const float RingAlpha = 0.85f;
        private const float GlowAlpha = 0.35f;
        private const float BodyAlpha = 0.45f;
        private const float HeldBodyAlpha = 0.8f;

        private static readonly float[] ArrowAngles = { 90f, 180f, 0f, -90f };

        private readonly SpriteLibrary sprites;
        private readonly Control root;
        private readonly NinePatchRect body;
        private readonly TextureRect tail;
        private readonly TextureRect glow;
        private readonly TextureRect head;
        private readonly TextureRect ring;

        private NoteStyle style;
        private int shownLane = -1;
        private Color tint;
        private bool isHold;
        private bool isHolding;
        private bool isDimmed;

        public NoteView(Node parent, SpriteLibrary sprites, NoteStyle style)
        {
            this.sprites = sprites;
            root = UiKit.NewRect("Note", parent);
            UiLayout.Place(root, Vector2.Zero, new Vector2(0.5f, 0.5f), Vector2.Zero, new Vector2(HeadSize, HeadSize));

            const int border = (int)SpriteLibrary.PillBorder;
            body = new NinePatchRect { Name = "Body", Texture = sprites.Pill, MouseFilter = Control.MouseFilterEnum.Ignore, PatchMarginLeft = border, PatchMarginTop = border, PatchMarginRight = border, PatchMarginBottom = border };
            root.AddChild(body);
            UiLayout.Place(body, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.Zero, new Vector2(BodyWidth, 0f));
            tail = UiKit.NewImage("Tail", root, sprites.Circle, Colors.White);
            UiLayout.Place(tail, new Vector2(0.5f, 0.5f), Vector2.Zero, new Vector2(TailSize, TailSize));
            glow = UiKit.NewImage("Glow", root, sprites.Glow, Colors.White);
            UiLayout.Place(glow, new Vector2(0.5f, 0.5f), Vector2.Zero, new Vector2(GlowSize, GlowSize));
            head = UiKit.NewImage("Head", root, sprites.Circle, Colors.White);
            UiLayout.Place(head, new Vector2(0.5f, 0.5f), Vector2.Zero, new Vector2(HeadSize, HeadSize));
            ring = UiKit.NewImage("Ring", root, sprites.Ring, Colors.White);
            UiLayout.Place(ring, new Vector2(0.5f, 0.5f), Vector2.Zero, new Vector2(HeadSize, HeadSize));

            SetHold(false);
            SetStyle(style);
            root.Visible = false;
        }

        public static float ArrowAngle(int lane)
        {
            return ArrowAngles[lane];
        }

        public void SetStyle(NoteStyle value)
        {
            style = value;
            shownLane = -1;
            head.Texture = value == NoteStyle.Arrows ? sprites.Arrow : sprites.Circle;
            ring.Texture = value == NoteStyle.Arrows ? sprites.ArrowOutline : sprites.Ring;
        }

        public void Show(float headY, float tailY, int lane, bool hold, bool holding, bool dimmed)
        {
            if (!root.Visible)
                root.Visible = true;

            UiLayout.SetPosition(root, new Vector2(PlayfieldView.LaneCenter(lane), headY));
            if (lane != shownLane)
                Orient(lane);
            if (hold != isHold)
                SetHold(hold);
            if (hold)
            {
                float length = Mathf.Max(0f, tailY - headY);
                UiLayout.SetSize(body, new Vector2(BodyWidth, length));
                UiLayout.SetPosition(tail, new Vector2(0f, length));
            }

            Color color = RhythmTheme.Lane(lane);
            if (color != tint || holding != isHolding || dimmed != isDimmed)
                Recolor(color, holding, dimmed);
        }

        public void Hide()
        {
            if (root.Visible)
                root.Visible = false;
        }

        private void Orient(int lane)
        {
            shownLane = lane;
            float angle = style == NoteStyle.Arrows ? ArrowAngle(lane) : 0f;
            UiLayout.SetRotation(head, angle);
            UiLayout.SetRotation(ring, angle);
        }

        private void SetHold(bool hold)
        {
            isHold = hold;
            body.Visible = hold;
            tail.Visible = hold;
        }

        private void Recolor(Color color, bool holding, bool dimmed)
        {
            tint = color;
            isHolding = holding;
            isDimmed = dimmed;

            head.SelfModulate = dimmed ? RhythmTheme.Missed : color;
            ring.SelfModulate = dimmed ? RhythmTheme.Missed : UiTheme.Fade(Colors.White, RingAlpha);
            glow.SelfModulate = dimmed ? UiTheme.Clear : UiTheme.Fade(color, holding ? GlowAlpha * 1.6f : GlowAlpha);
            body.SelfModulate = dimmed ? RhythmTheme.Missed : UiTheme.Fade(color, holding ? HeldBodyAlpha : BodyAlpha);
            tail.SelfModulate = dimmed ? RhythmTheme.Missed : UiTheme.Fade(color, 0.9f);
        }
    }
}
