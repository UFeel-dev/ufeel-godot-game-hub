using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorTargetIndicator : Control
    {
        private static readonly Color MarkerColor = new(1f, 0.3f, 0.22f, 0.95f);
        private const float MarkerSize = 48f;
        private const float EdgeMargin = 36f;
        private bool isOffscreen;

        public SurvivorTargetIndicator()
        {
            CustomMinimumSize = new Vector2(MarkerSize, MarkerSize);
            Size = CustomMinimumSize;
            MouseFilter = MouseFilterEnum.Ignore;
            Visible = false;
        }

        public void Track(SurvivorEnemyBase? target)
        {
            if (target == null || !target.IsActive)
            {
                Visible = false;
                return;
            }

            Vector2 viewport = GetViewportRect().Size;
            Vector2 targetPosition = GetViewport().GetCanvasTransform() * target.Position.ToGodot();
            Vector2 center = viewport / 2f;
            Vector2 direction = targetPosition - center;
            isOffscreen = targetPosition.X < 0f || targetPosition.Y < 0f ||
                          targetPosition.X > viewport.X || targetPosition.Y > viewport.Y;

            if (isOffscreen && direction.LengthSquared() > 0f)
            {
                float horizontalScale = Mathf.Abs(direction.X) > 0f
                    ? (center.X - EdgeMargin) / Mathf.Abs(direction.X)
                    : float.PositiveInfinity;
                float verticalScale = Mathf.Abs(direction.Y) > 0f
                    ? (center.Y - EdgeMargin) / Mathf.Abs(direction.Y)
                    : float.PositiveInfinity;
                targetPosition = center + (direction * Mathf.Min(horizontalScale, verticalScale));
                Rotation = direction.Angle();
            }
            else
            {
                Rotation = 0f;
            }

            Position = targetPosition - (Size / 2f);
            Visible = true;
            QueueRedraw();
        }

        public override void _Draw()
        {
            Vector2 center = Size / 2f;
            DrawArc(center, 17f, 0f, Mathf.Tau, 36, MarkerColor, 2f, true);
            DrawLine(center + new Vector2(-24f, 0f), center + new Vector2(-12f, 0f), MarkerColor, 2f);
            DrawLine(center + new Vector2(12f, 0f), center + new Vector2(24f, 0f), MarkerColor, 2f);
            DrawLine(center + new Vector2(0f, -24f), center + new Vector2(0f, -12f), MarkerColor, 2f);
            DrawLine(center + new Vector2(0f, 12f), center + new Vector2(0f, 24f), MarkerColor, 2f);
            DrawCircle(center, 3f, MarkerColor);

            if (isOffscreen)
            {
                DrawColoredPolygon(
                    new[]
                    {
                        center + new Vector2(20f, 0f),
                        center + new Vector2(10f, -6f),
                        center + new Vector2(10f, 6f),
                    },
                    MarkerColor);
            }
        }
    }
}
