using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorArenaSanctuary : Node2D
    {
        private const float Radius = 520f;

        public SurvivorArenaTheme Theme { get; set; } = new();

        public override void _Draw()
        {
            DrawCircle(Vector2.Zero, Radius, Theme.SanctuaryFill);
            DrawArc(Vector2.Zero, 370f, 0f, Mathf.Tau, 96, Theme.SanctuaryRune, 3f, true);
            DrawArc(Vector2.Zero, 500f, 0f, Mathf.Tau, 128, Theme.SanctuaryRune, 2f, true);
            for (int i = 0; i < 8; i++)
            {
                Vector2 direction = Vector2.FromAngle(i * Mathf.Tau / 8f);
                DrawLine(direction * 390f, direction * 465f, Theme.SanctuaryRune, 4f, true);
                DrawCircle(direction * 480f, 7f, Theme.SanctuaryRune);
            }
        }
    }
}
