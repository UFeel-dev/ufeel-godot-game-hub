using Godot;

namespace GameHub.Survivor
{
    public enum SurvivorPickupKind
    {
        Heart,
        Magnet,
        Bomb,
        Chest,
    }

    public partial class SurvivorPickup : Node2D
    {
        private const float CollectionDistance = 40f;
        private const float Lifetime = 20f;
        private const float BlinkTime = 3f;
        private const float BobHeight = 5f;

        private static readonly Color HeartColor = new(1f, 0.3f, 0.38f);
        private static readonly Color MagnetColor = new(0.95f, 0.25f, 0.25f);
        private static readonly Color MagnetTipColor = new(0.85f, 0.88f, 0.92f);
        private static readonly Color BombColor = new(0.16f, 0.16f, 0.2f);
        private static readonly Color FuseColor = new(1f, 0.75f, 0.2f);
        private static readonly Color GlowColor = new(1f, 1f, 1f, 0.18f);
        private static readonly Color ChestColor = new(0.55f, 0.32f, 0.15f);
        private static readonly Color ChestTrimColor = new(1f, 0.82f, 0.3f);

        private SurvivorGameManager manager = null!;
        private SurvivorPlayerController player = null!;
        private SurvivorPickupKind kind;
        private float elapsed;

        public static void Spawn(Node parent, Vector2 globalPosition, SurvivorPickupKind kind)
        {
            SurvivorPickup pickup = new() { kind = kind, ZIndex = 5 };
            pickup.AddToGroup(SurvivorGameManager.RunEntityGroup);
            parent.AddChild(pickup);
            pickup.GlobalPosition = globalPosition;
        }

        public override void _Ready()
        {
            manager = (GetTree().GetFirstNodeInGroup(SurvivorGameManager.ManagerGroup) as SurvivorGameManager)!;
            player = (GetTree().GetFirstNodeInGroup(SurvivorPlayerController.PlayerGroup) as SurvivorPlayerController)!;
            if (manager == null || player == null)
            {
                GD.PushError($"{nameof(SurvivorPickup)} needs the Survivor player and manager.");
                QueueFree();
            }
        }

        public override void _Process(double delta)
        {
            elapsed += (float)delta;
            if (elapsed >= Lifetime)
            {
                QueueFree();
                return;
            }

            Visible = elapsed < Lifetime - BlinkTime || Mathf.PosMod(elapsed, 0.25f) < 0.15f;
            if (GlobalPosition.DistanceSquaredTo(player.GlobalPosition) <= CollectionDistance * CollectionDistance)
            {
                manager.CollectPickup(kind, GlobalPosition);
                QueueFree();
                return;
            }

            QueueRedraw();
        }

        public override void _Draw()
        {
            Vector2 center = new(0f, Mathf.Sin(elapsed * 4f) * BobHeight);
            DrawCircle(center, 20f, GlowColor);
            switch (kind)
            {
                case SurvivorPickupKind.Heart:
                    DrawCircle(center + new Vector2(-5f, -3f), 6.5f, HeartColor);
                    DrawCircle(center + new Vector2(5f, -3f), 6.5f, HeartColor);
                    DrawColoredPolygon(
                        new[] { center + new Vector2(-11.5f, -1f), center + new Vector2(11.5f, -1f), center + new Vector2(0f, 12f) },
                        HeartColor);
                    break;
                case SurvivorPickupKind.Magnet:
                    DrawArc(center + new Vector2(0f, -2f), 9f, 0f, Mathf.Pi, 16, MagnetColor, 6f, true);
                    DrawLine(center + new Vector2(-9f, -2f), center + new Vector2(-9f, -10f), MagnetColor, 6f);
                    DrawLine(center + new Vector2(9f, -2f), center + new Vector2(9f, -10f), MagnetColor, 6f);
                    DrawRect(new Rect2(center + new Vector2(-12f, -14f), new Vector2(6f, 5f)), MagnetTipColor);
                    DrawRect(new Rect2(center + new Vector2(6f, -14f), new Vector2(6f, 5f)), MagnetTipColor);
                    break;
                case SurvivorPickupKind.Chest:
                    DrawCircle(center, 26f, new Color(ChestTrimColor, 0.25f + (0.15f * Mathf.Sin(elapsed * 5f))));
                    DrawRect(new Rect2(center + new Vector2(-14f, -8f), new Vector2(28f, 18f)), ChestColor);
                    DrawRect(new Rect2(center + new Vector2(-14f, -12f), new Vector2(28f, 6f)), ChestTrimColor);
                    DrawRect(new Rect2(center + new Vector2(-3f, -4f), new Vector2(6f, 7f)), ChestTrimColor);
                    break;
                default:
                    DrawCircle(center + new Vector2(0f, 2f), 10f, BombColor);
                    DrawLine(center + new Vector2(4f, -6f), center + new Vector2(9f, -13f), FuseColor, 2f);
                    DrawCircle(center + new Vector2(9f, -13f), 2.5f + (Mathf.Abs(Mathf.Sin(elapsed * 12f)) * 1.5f), FuseColor);
                    break;
            }
        }
    }
}
