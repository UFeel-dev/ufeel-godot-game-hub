using Godot;

namespace GameHub.Survivor
{
    public abstract partial class SurvivorBossLook : Node2D
    {
        private const float GazeSpeed = 6f;
        private const int GlowLayers = 18;
        private const float GlowLayerAlpha = 0.055f;

        private SurvivorBossBase? boss;
        private Node2D? player;

        protected float Time { get; private set; }

        protected int Phase => boss?.Phase ?? 0;

        protected float Fury => Mathf.Clamp(Phase / 2f, 0f, 1f);

        protected Vector2 Gaze { get; private set; } = Vector2.Down;

        public override void _Ready()
        {
            ShowBehindParent = true;
            Node? node = GetParent();
            while (node != null && node is not SurvivorBossBase)
                node = node.GetParent();

            boss = node as SurvivorBossBase;
            player = GetTree().GetFirstNodeInGroup(SurvivorPlayerController.PlayerGroup) as Node2D;
            Time = GD.Randf() * 10f;
        }

        public override void _Process(double delta)
        {
            float deltaTime = (float)delta;
            Time += deltaTime;
            if (player != null && IsInstanceValid(player))
            {
                Vector2 local = ToLocal(player.GlobalPosition);
                if (local.LengthSquared() > 1f)
                    Gaze = Gaze.Lerp(local.Normalized(), Mathf.Min(1f, GazeSpeed * deltaTime));
            }

            Animate(deltaTime);
            QueueRedraw();
        }

        protected virtual void Animate(float deltaTime)
        {
        }

        protected void Glow(Vector2 center, float radius, Color color)
        {
            Color layer = color with { A = color.A * GlowLayerAlpha };
            for (int i = GlowLayers; i >= 1; i--)
                DrawCircle(center, radius * i / GlowLayers, layer);
        }

        protected void Ellipse(Vector2 center, Vector2 radii, Color color)
        {
            DrawSetTransform(center, 0f, radii);
            DrawCircle(Vector2.Zero, 1f, color);
            DrawSetTransformMatrix(Transform2D.Identity);
        }

        protected void Eye(Vector2 center, float width, float slant, Color color)
        {
            Glow(center, width * 2.6f, color with { A = 0.9f });
            Vector2[] almond =
            {
                center + new Vector2(-width, -slant),
                center + new Vector2(0f, -width * 0.5f),
                center + new Vector2(width, slant),
                center + new Vector2(0f, width * 0.35f),
            };
            DrawColoredPolygon(almond, color);
            DrawCircle(center, width * 0.28f, new Color(1f, 1f, 1f, color.A * 0.9f));
        }

        protected static Vector2[] Blob(Vector2 center, float radius, int points, float roughness, float seed)
        {
            Vector2[] result = new Vector2[points];
            for (int i = 0; i < points; i++)
            {
                float angle = Mathf.Tau * i / points;
                float wobble = 1f + (roughness * Mathf.Sin((i * 2.7f) + seed) * Mathf.Cos((i * 1.3f) + (seed * 0.5f)));
                result[i] = center + (Vector2.FromAngle(angle) * radius * wobble);
            }

            return result;
        }
    }
}
