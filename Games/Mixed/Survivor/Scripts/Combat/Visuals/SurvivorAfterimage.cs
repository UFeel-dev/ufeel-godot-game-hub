using Godot;

namespace GameHub.Survivor
{
    /// <summary>A fading copy of the player's silhouette left behind while moving fast.</summary>
    public partial class SurvivorAfterimage : Node2D
    {
        private const float Lifetime = 0.3f;

        private static readonly Vector2[] Silhouette =
        {
            new(0f, -15f), new(13f, -7f), new(13f, 7f), new(0f, 15f), new(-13f, 7f), new(-13f, -7f),
        };

        private Color color;
        private float timeLeft = Lifetime;

        public static void Spawn(Node parent, Vector2 globalPosition, Color color)
        {
            SurvivorAfterimage afterimage = new() { color = color, ZIndex = -1 };
            afterimage.AddToGroup(SurvivorGameManager.RunEntityGroup);
            parent.AddChild(afterimage);
            afterimage.GlobalPosition = globalPosition;
        }

        public override void _Process(double delta)
        {
            timeLeft -= (float)delta;
            if (timeLeft <= 0f)
            {
                QueueFree();
                return;
            }

            QueueRedraw();
        }

        public override void _Draw()
        {
            DrawColoredPolygon(Silhouette, new Color(color, color.A * (timeLeft / Lifetime)));
        }
    }
}
