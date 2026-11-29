using GameHub.Common;
using Godot;

namespace GameHub.RhythmGame
{
    public sealed class HudLayoutView
    {
        private const float Padding = 10f;
        private const float Thickness = 2f;

        private readonly Control frame;
        private readonly TextureRect[] edges = new TextureRect[4];
        private readonly Label label;

        public HudLayoutView(UiKit kit, Node parent)
        {
            frame = UiKit.NewRect("Selection", parent);
            for (int i = 0; i < edges.Length; i++)
                edges[i] = kit.NewSolid("Edge", frame, UiTheme.Accent);

            UiLayout.Place(edges[0], new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.Zero, Vector2.Zero);
            UiLayout.Place(edges[1], new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), Vector2.Zero, Vector2.Zero);
            UiLayout.Place(edges[2], new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.Zero, Vector2.Zero);
            UiLayout.Place(edges[3], new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.Zero, Vector2.Zero);

            label = kit.NewText("Label", frame, UiTheme.Small, true, TextAlign.BottomLeft, UiTheme.Accent);
            UiLayout.Place(label, new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(0f, 6f), new Vector2(300f, 28f));

            frame.Visible = false;
        }

        public void SetVisible(bool visible)
        {
            frame.Visible = visible;
        }

        public void Frame(Control target, string text)
        {
            Vector2 size = UiLayout.GetSize(target) + (Vector2.One * (Padding * 2f));
            Node parent = target.GetParent();
            if (frame.GetParent() != parent)
                frame.Reparent(parent, false);
            parent.MoveChild(frame, -1);
            UiLayout.Place(frame, new Vector2(target.AnchorLeft, 1f - target.AnchorBottom), new Vector2(0.5f, 0.5f), UiLayout.GetPosition(target), size);
            UiLayout.SetSize(edges[0], new Vector2(size.X, Thickness));
            UiLayout.SetSize(edges[1], new Vector2(size.X, Thickness));
            UiLayout.SetSize(edges[2], new Vector2(Thickness, size.Y));
            UiLayout.SetSize(edges[3], new Vector2(Thickness, size.Y));
            label.Text = text;
        }
    }
}
