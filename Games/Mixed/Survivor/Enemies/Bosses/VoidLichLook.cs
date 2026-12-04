using Godot;

namespace GameHub.Survivor
{
    public partial class VoidLichLook : SurvivorBossLook
    {
        private const int Tatters = 9;
        private const int Runes = 8;

        private static readonly Color Robe = new(0.12f, 0.06f, 0.2f);
        private static readonly Color RobeEdge = new(0.28f, 0.12f, 0.42f);
        private static readonly Color Void = new(0.55f, 0.25f, 1f);
        private static readonly Color Wrath = new(1f, 0.2f, 0.55f);
        private static readonly Color Bone = new(0.86f, 0.84f, 0.76f);
        private static readonly Color SoulLight = new(0.6f, 1f, 1f);

        [Export] private bool ghost;

        public override void _Draw()
        {
            float alpha = ghost ? 0.6f : 1f;
            float bob = Mathf.Sin(Time * 2f) * 5f;
            Color power = Void.Lerp(Wrath, Fury) with { A = alpha };
            Vector2 lift = new(0f, bob);

            Ellipse(new Vector2(0f, 50f), new Vector2(44f - (bob * 0.8f), 12f), new Color(0f, 0f, 0f, 0.4f * alpha));
            Glow(lift, 105f + (16f * Phase), power with { A = 0.55f * alpha });
            DrawRuneRing(76f, Time * 0.6f, power with { A = 0.7f * alpha });
            if (Phase >= 1)
                DrawRuneRing(94f, -Time * 0.9f, Wrath with { A = 0.55f * alpha });

            DrawRobe(lift, alpha, bob);
            DrawHands(lift, alpha, power);
            DrawFace(lift, alpha);
            DrawCrown(lift, alpha, power);
            if (!ghost)
                DrawSouls(lift);
        }

        private void DrawRuneRing(float radius, float spin, Color color)
        {
            DrawArc(Vector2.Zero, radius, 0f, Mathf.Tau, 64, color with { A = color.A * 0.6f }, 2f, true);
            for (int i = 0; i < Runes; i++)
            {
                float angle = spin + (Mathf.Tau * i / Runes);
                Vector2 center = Vector2.FromAngle(angle) * radius;
                Vector2 along = Vector2.FromAngle(angle + (Mathf.Pi * 0.5f)) * 6f;
                Vector2 outward = Vector2.FromAngle(angle) * 6f;
                switch (i % 3)
                {
                    case 0:
                        DrawPolyline(new[] { center - along, center + outward, center + along, center - along }, color, 2f, true);
                        break;
                    case 1:
                        DrawLine(center - along, center + along, color, 2f, true);
                        DrawLine(center - outward, center + outward, color, 2f, true);
                        break;
                    default:
                        DrawArc(center, 5f, 0f, Mathf.Tau, 12, color, 2f, true);
                        DrawCircle(center, 1.8f, color);
                        break;
                }
            }
        }

        private void DrawRobe(Vector2 lift, float alpha, float bob)
        {
            Vector2[] robe = new Vector2[5 + Tatters];
            robe[0] = lift + new Vector2(0f, -58f);
            robe[1] = lift + new Vector2(18f, -40f);
            robe[2] = lift + new Vector2(32f, -18f);
            robe[3] = lift + new Vector2(38f, 10f);
            for (int i = 0; i < Tatters; i++)
            {
                float t = (float)i / (Tatters - 1);
                float x = Mathf.Lerp(44f, -44f, t);
                float depth = i % 2 == 0 ? 48f : 34f;
                float sway = Mathf.Sin((Time * 3f) + (i * 0.9f)) * 4f;
                robe[4 + i] = lift + new Vector2(x + sway, depth + (bob * 0.3f * (i % 2)));
            }

            robe[4 + Tatters] = lift + new Vector2(-38f, 10f);
            Vector2[] full = new Vector2[robe.Length + 2];
            robe.CopyTo(full, 0);
            full[^2] = lift + new Vector2(-32f, -18f);
            full[^1] = lift + new Vector2(-18f, -40f);
            DrawColoredPolygon(full, Robe with { A = alpha });
            Vector2[] outline = new Vector2[full.Length + 1];
            full.CopyTo(outline, 0);
            outline[^1] = full[0];
            DrawPolyline(outline, RobeEdge with { A = alpha }, 2f, true);
            DrawLine(lift + new Vector2(0f, -10f), lift + new Vector2(0f, 40f), RobeEdge with { A = 0.7f * alpha }, 2f, true);
        }

        private void DrawFace(Vector2 lift, float alpha)
        {
            Ellipse(lift + new Vector2(0f, -26f), new Vector2(17f, 20f), new Color(0.01f, 0f, 0.03f, alpha));
            Vector2 look = Gaze * 2f;
            Vector2[] skull =
            {
                lift + look + new Vector2(-10f, -34f),
                lift + look + new Vector2(10f, -34f),
                lift + look + new Vector2(12f, -24f),
                lift + look + new Vector2(6f, -14f),
                lift + look + new Vector2(-6f, -14f),
                lift + look + new Vector2(-12f, -24f),
            };
            DrawColoredPolygon(skull, Bone with { A = alpha });
            Color eyes = SoulLight.Lerp(Wrath, Fury) with { A = alpha };
            Eye(lift + look + new Vector2(-5f, -26f), 4.5f, 2f, eyes);
            Eye(lift + look + new Vector2(5f, -26f), 4.5f, -2f, eyes);
            for (int i = -2; i <= 2; i++)
                DrawLine(lift + look + new Vector2(i * 2.4f, -17f), lift + look + new Vector2(i * 2.4f, -14f), new Color(0.05f, 0.02f, 0.08f, alpha), 1.2f);
        }

        private void DrawCrown(Vector2 lift, float alpha, Color power)
        {
            Vector2 center = lift + new Vector2(0f, -60f);
            for (int i = -2; i <= 2; i++)
            {
                float height = 20f - (Mathf.Abs(i) * 5.5f);
                Vector2 root = center + new Vector2(i * 7f, 4f);
                DrawColoredPolygon(new[] { root + new Vector2(-4f, 0f), root + new Vector2(i * 2f, -height), root + new Vector2(4f, 0f) }, new Color(0.7f, 0.6f, 0.3f, alpha));
            }

            DrawCircle(center + new Vector2(0f, -1f), 3f, power);
        }

        private void DrawHands(Vector2 lift, float alpha, Color power)
        {
            float reach = Mathf.Sin(Time * 1.5f) * 3f;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector2 palm = lift + new Vector2(sign * (46f + reach), 4f);
                for (int f = -1; f <= 1; f++)
                    DrawLine(palm, palm + new Vector2(sign * 9f, (f * 6f) - 4f), Bone with { A = alpha }, 2f, true);

                DrawLine(palm, lift + new Vector2(sign * 30f, -14f), Bone with { A = alpha }, 3f, true);
            }

            Vector2 orb = lift + new Vector2(58f + reach, -6f);
            float pulse = 0.5f + (0.5f * Mathf.Sin(Time * 4f));
            Glow(orb, 20f + (6f * pulse), power);
            DrawCircle(orb, 6f + pulse, power.Lightened(0.4f));
        }

        private void DrawSouls(Vector2 lift)
        {
            int count = 3 + (2 * Phase);
            for (int i = 0; i < count; i++)
            {
                float angle = (Time * 1.4f) + (Mathf.Tau * i / count);
                Vector2 position = lift + (Vector2.FromAngle(angle) * 62f);
                for (int trail = 4; trail >= 0; trail--)
                {
                    Vector2 behind = lift + (Vector2.FromAngle(angle - (trail * 0.08f)) * 62f);
                    DrawCircle(behind, 4f - (trail * 0.6f), SoulLight with { A = 0.6f - (trail * 0.11f) });
                }

                DrawCircle(position, 2f, Colors.White);
            }
        }
    }
}
