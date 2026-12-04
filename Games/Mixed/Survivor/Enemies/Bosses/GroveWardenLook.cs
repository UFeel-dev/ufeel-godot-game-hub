using Godot;

namespace GameHub.Survivor
{
    public partial class GroveWardenLook : SurvivorBossLook
    {
        private const int ThornCount = 18;
        private const float BodyRadius = 46f;

        private static readonly Color Bark = new(0.2f, 0.13f, 0.08f);
        private static readonly Color BarkLight = new(0.34f, 0.23f, 0.13f);
        private static readonly Color Moss = new(0.24f, 0.5f, 0.18f);
        private static readonly Color Blight = new(0.55f, 1f, 0.3f);
        private static readonly Color Rage = new(1f, 0.3f, 0.12f);
        private static readonly Color Hollow = new(0.04f, 0.03f, 0.02f);

        private static readonly Vector2[][] Cracks =
        {
            new Vector2[] { new(-6f, 18f), new(-14f, 26f), new(-12f, 36f), new(-20f, 42f) },
            new Vector2[] { new(10f, 16f), new(20f, 24f), new(26f, 22f), new(36f, 30f) },
            new Vector2[] { new(-22f, -4f), new(-32f, 0f), new(-38f, -8f) },
            new Vector2[] { new(24f, -2f), new(34f, 4f), new(40f, -2f) },
        };

        public override void _Draw()
        {
            Color energy = Blight.Lerp(Rage, Fury);
            float pulse = 0.5f + (0.5f * Mathf.Sin(Time * (2.2f + Phase)));

            Ellipse(new Vector2(0f, 34f), new Vector2(72f, 24f), new Color(0f, 0f, 0f, 0.45f));
            Glow(Vector2.Zero, 110f + (12f * pulse) + (18f * Phase), energy with { A = 0.6f });
            DrawThorns(energy);
            DrawAntlers(energy, pulse);

            DrawColoredPolygon(Blob(Vector2.Zero, BodyRadius, 14, 0.1f, 1.7f), Bark);
            DrawColoredPolygon(Blob(new Vector2(0f, -2f), BodyRadius - 8f, 14, 0.12f, 4.1f), BarkLight);
            DrawCircle(new Vector2(-26f, 20f), 9f, Moss);
            DrawCircle(new Vector2(28f, 16f), 7f, Moss);
            DrawCircle(new Vector2(-30f, -16f), 6f, Moss);

            Color crack = energy with { A = 0.35f + (0.55f * pulse * (0.4f + (0.6f * Fury))) };
            foreach (Vector2[] line in Cracks)
                DrawPolyline(line, crack, 3f, true);

            DrawColoredPolygon(Blob(new Vector2(0f, -4f), 24f, 10, 0.08f, 2.3f), Hollow);
            Vector2 look = Gaze * 3f;
            Color eyes = new Color(1f, 0.95f, 0.4f).Lerp(Rage, Fury);
            Eye(new Vector2(-10f, -10f) + look, 7f, 3f, eyes);
            Eye(new Vector2(10f, -10f) + look, 7f, -3f, eyes);
            DrawMaw(energy, pulse, look);
        }

        private void DrawThorns(Color energy)
        {
            float spin = Time * 0.2f;
            for (int i = 0; i < ThornCount; i++)
            {
                Vector2 direction = Vector2.FromAngle(spin + (Mathf.Tau * i / ThornCount));
                Vector2 side = direction.Orthogonal() * 7f;
                float length = 18f + (9f * Phase) + (4f * Mathf.Sin((Time * 3f) + i));
                Vector2 root = direction * (BodyRadius - 6f);
                Vector2 tip = direction * (BodyRadius + length);
                DrawColoredPolygon(new[] { root + side, tip, root - side }, Bark);
                DrawColoredPolygon(new[] { tip - (direction * 7f) + (side * 0.35f), tip, tip - (direction * 7f) - (side * 0.35f) }, energy);
            }
        }

        private void DrawAntlers(Color energy, float pulse)
        {
            float sway = Mathf.Sin(Time * 1.3f) * 2f;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector2 Mirror(float x, float y) => new((x * sign) + (sway * sign * 0.3f), y);
                Vector2[] main = { Mirror(14f, -36f), Mirror(26f, -62f), Mirror(46f, -84f), Mirror(52f, -106f) };
                DrawPolyline(main, Bark, 9f, true);
                DrawPolyline(new[] { Mirror(26f, -62f), Mirror(10f, -86f), Mirror(14f, -100f) }, Bark, 6f, true);
                DrawPolyline(new[] { Mirror(42f, -80f), Mirror(64f, -88f), Mirror(76f, -100f) }, Bark, 5f, true);
                DrawPolyline(new[] { Mirror(34f, -70f), Mirror(52f, -62f) }, Bark, 4f, true);
                Color tip = energy with { A = 0.5f + (0.5f * pulse) };
                DrawCircle(Mirror(52f, -106f), 3.5f, tip);
                DrawCircle(Mirror(14f, -100f), 3f, tip);
                DrawCircle(Mirror(76f, -100f), 3f, tip);
            }
        }

        private void DrawMaw(Color energy, float pulse, Vector2 look)
        {
            Vector2 center = new Vector2(0f, 8f) + (look * 0.5f);
            float open = 5f + (3f * pulse) + (2f * Phase);
            Vector2[] maw =
            {
                center + new Vector2(-14f, -2f),
                center + new Vector2(-8f, 2f),
                center + new Vector2(-4f, -1f),
                center + new Vector2(0f, 3f),
                center + new Vector2(4f, -1f),
                center + new Vector2(8f, 2f),
                center + new Vector2(14f, -2f),
                center + new Vector2(6f, open + 4f),
                center + new Vector2(-6f, open + 4f),
            };
            DrawColoredPolygon(maw, Hollow);
            Glow(center + new Vector2(0f, 4f), 14f, energy with { A = 0.5f + (0.4f * pulse) });
        }
    }
}
