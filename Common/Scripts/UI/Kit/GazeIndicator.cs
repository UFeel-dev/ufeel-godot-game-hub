using Godot;

namespace GameHub.Common
{
    public sealed class GazeIndicator
    {
        public const float Height = 96f;

        private const float Width = 420f;
        private const float ArrowSize = 26f;
        private const float ArrowOffset = 64f;
        private const float RingSize = 40f;
        private const float IconY = 24f;
        private const string Instructions = "Look left or right to move, close your eyes to select";

        private readonly TextureRect left;
        private readonly TextureRect right;
        private readonly TextureRect ring;
        private readonly TextureRect disc;

        public GazeIndicator(UiKit kit, Node parent)
        {
            Root = UiKit.NewRect("Gaze", parent);
            UiLayout.SetSize(Root, new Vector2(Width, Height));

            Vector2 top = new(0.5f, 1f);
            left = Arrow(kit, "Left", 90f, new Vector2(-ArrowOffset, -IconY));
            right = Arrow(kit, "Right", -90f, new Vector2(ArrowOffset, -IconY));

            ring = UiKit.NewImage("Ring", Root, kit.Sprites.Ring, UiTheme.TextFaint);
            UiLayout.Place(ring, top, new Vector2(0.5f, 0.5f), new Vector2(0f, -IconY), Vector2.One * RingSize);
            disc = UiKit.NewImage("Disc", ring, kit.Sprites.Circle, UiTheme.Accent);
            UiLayout.Place(disc, new Vector2(0.5f, 0.5f), Vector2.Zero, Vector2.One * RingSize);

            Label caption = kit.NewText("Caption", Root, UiTheme.Tiny, false, TextAlign.Top, UiTheme.TextDim);
            UiLayout.Row(caption, (2f * IconY) + 8f, 28f);
            caption.Text = Instructions;
        }

        public Control Root { get; }

        public void Set(int direction, float stepProgress, float confirmProgress)
        {
            left.SelfModulate = ArrowColor(direction < 0, stepProgress);
            right.SelfModulate = ArrowColor(direction > 0, stepProgress);
            ring.SelfModulate = confirmProgress > 0f ? UiTheme.Accent : UiTheme.TextFaint;
            disc.Scale = Vector2.One * confirmProgress;
        }

        private static Color ArrowColor(bool active, float progress)
        {
            return active ? UiTheme.Text.Lerp(UiTheme.Accent, progress) : UiTheme.TextFaint;
        }

        private TextureRect Arrow(UiKit kit, string name, float angle, Vector2 position)
        {
            TextureRect arrow = UiKit.NewImage(name, Root, kit.Sprites.Triangle, UiTheme.TextFaint);
            UiLayout.Place(arrow, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), position, Vector2.One * ArrowSize);
            UiLayout.SetRotation(arrow, angle);
            return arrow;
        }
    }
}
