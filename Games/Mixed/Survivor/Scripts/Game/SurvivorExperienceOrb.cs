using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorExperienceOrb : Node2D
    {
        [Export(PropertyHint.Range, "1,2000,1,or_greater")] private float pickupRadius = 96f;
        [Export(PropertyHint.Range, "1,2000,1,or_greater")] private float attractionSpeed = 520f;
        [Export(PropertyHint.Range, "1,100,1,or_greater")] private float collectionDistance = 20f;

        private SurvivorGameManager? manager;
        private SurvivorPlayerController? player;
        private int experienceAmount = 1;

        public override void _Ready()
        {
            manager = GetTree().GetFirstNodeInGroup(SurvivorGameManager.ManagerGroup) as SurvivorGameManager;
            player = GetTree().GetFirstNodeInGroup(SurvivorPlayerController.PlayerGroup) as SurvivorPlayerController;
            if (manager == null || player == null ||
                !float.IsFinite(pickupRadius) || pickupRadius <= 0f ||
                !float.IsFinite(attractionSpeed) || attractionSpeed <= 0f ||
                !float.IsFinite(collectionDistance) || collectionDistance <= 0f)
            {
                GD.PushError($"{nameof(SurvivorExperienceOrb)} needs the Survivor player and manager, plus positive pickup settings.");
                SetProcess(false);
            }
        }

        public override void _Process(double delta)
        {
            if (manager?.IsPlaying != true || player == null || !GodotObject.IsInstanceValid(player))
                return;

            Vector2 toPlayer = player.GlobalPosition - GlobalPosition;
            float distance = toPlayer.Length();
            if (distance > pickupRadius * manager.PickupRangeMultiplier)
                return;

            if (distance <= collectionDistance)
            {
                manager.CollectExperience(experienceAmount);
                QueueFree();
                return;
            }

            float currentAttractionSpeed = attractionSpeed * manager.OrbAttractionMultiplier;
            GlobalPosition += toPlayer * (Mathf.Min(currentAttractionSpeed * (float)delta, distance) / distance);
            Rotation += (float)delta * 1.8f;
        }

        public void Initialize(int amount)
        {
            if (amount <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(amount));

            experienceAmount = amount;
        }

        public override void _Draw()
        {
            DrawCircle(Vector2.Zero, 12f, new Color(0.18f, 0.88f, 1f, 0.2f));
            DrawColoredPolygon(
                new[]
                {
                    new Vector2(0f, -9f),
                    new Vector2(7f, 0f),
                    new Vector2(0f, 9f),
                    new Vector2(-7f, 0f),
                },
                new Color(0.43f, 0.96f, 1f));
            DrawColoredPolygon(
                new[]
                {
                    new Vector2(0f, -5f),
                    new Vector2(3f, 0f),
                    new Vector2(0f, 5f),
                    new Vector2(-3f, 0f),
                },
                Colors.White);
        }
    }
}
