using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorBurst : Node2D
    {
        private const int ShardCount = 8;

        private readonly float[] shardAngles = new float[ShardCount];
        private float radius;
        private float lifetime;
        private Color color;
        private float elapsed;

        public static void Spawn(Node parent, Vector2 globalPosition, float radius, Color color, float lifetime = 0.35f)
        {
            SurvivorBurst burst = new()
            {
                radius = radius,
                color = color,
                lifetime = lifetime,
                ZIndex = 10,
            };
            for (int i = 0; i < ShardCount; i++)
                burst.shardAngles[i] = (i * Mathf.Tau / ShardCount) + (float)GD.RandRange(-0.3, 0.3);

            burst.AddToGroup(SurvivorGameManager.RunEntityGroup);
            parent.AddChild(burst);
            burst.GlobalPosition = globalPosition;
        }

        public override void _Process(double delta)
        {
            elapsed += (float)delta;
            if (elapsed >= lifetime)
            {
                QueueFree();
                return;
            }

            QueueRedraw();
        }

        public override void _Draw()
        {
            float progress = elapsed / lifetime;
            float easeOut = 1f - ((1f - progress) * (1f - progress));
            Color faded = new(color, 1f - progress);
            float width = Mathf.Max(2f, radius * 0.07f);
            DrawCircle(Vector2.Zero, radius * 0.4f * (1f - progress), faded);
            DrawArc(Vector2.Zero, radius * easeOut, 0f, Mathf.Tau, 48, faded, width, true);
            foreach (float angle in shardAngles)
            {
                Vector2 direction = Vector2.FromAngle(angle);
                DrawLine(direction * radius * 1.3f * easeOut * 0.5f, direction * radius * 1.3f * easeOut, faded, width, true);
            }
        }
    }
}
