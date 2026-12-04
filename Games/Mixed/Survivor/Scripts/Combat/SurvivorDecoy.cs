using Godot;

namespace GameHub.Survivor
{
    /// <summary>A copy of the player that draws nearby enemies, takes their hits, and explodes when it expires or breaks.</summary>
    public partial class SurvivorDecoy : Node2D
    {
        private const string DecoyGroup = "SurvivorDecoys";
        private const float FadeDuration = 0.2f;
        private const float HitFlashDuration = 0.12f;

        private SurvivorSpellContext context = null!;
        private SurvivorStrikeSpellEffect? explosion;
        private float timeLeft;
        private float duration;
        private int healthLeft;
        private float attractRadius;
        private float hitFlashRemaining;

        public static SurvivorDecoy? FindAttracting(SceneTree tree, Vector2 position)
        {
            SurvivorDecoy? nearest = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (Node node in tree.GetNodesInGroup(DecoyGroup))
            {
                if (node is not SurvivorDecoy decoy || decoy.healthLeft <= 0)
                    continue;

                float distance = decoy.GlobalPosition.DistanceSquaredTo(position);
                if (distance <= decoy.attractRadius * decoy.attractRadius && distance < nearestDistance)
                {
                    nearest = decoy;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }

        public void Initialize(SurvivorSpellContext context, float duration, int health, float attractRadius, SurvivorStrikeSpellEffect? explosion)
        {
            this.context = context;
            this.duration = duration;
            this.explosion = explosion;
            this.attractRadius = attractRadius * context.AreaMultiplier;
            timeLeft = duration;
            healthLeft = health;
            AddToGroup(DecoyGroup);
        }

        public void TakeHit(int damage)
        {
            if (healthLeft <= 0)
                return;

            healthLeft -= damage;
            hitFlashRemaining = HitFlashDuration;
            if (healthLeft <= 0)
                Explode();
        }

        public override void _PhysicsProcess(double delta)
        {
            float deltaTime = (float)delta;
            timeLeft -= deltaTime;
            hitFlashRemaining = Mathf.Max(0f, hitFlashRemaining - deltaTime);
            float alpha = Mathf.Clamp(Mathf.Min(duration - timeLeft, timeLeft) / FadeDuration, 0f, 1f);
            Modulate = hitFlashRemaining > 0f ? new Color(1.6f, 1.6f, 1.6f, alpha) : new Color(1f, 1f, 1f, alpha);
            if (timeLeft <= 0f)
                Explode();
        }

        private void Explode()
        {
            if (IsQueuedForDeletion())
                return;

            healthLeft = 0;
            explosion?.Spawn(context, GlobalPosition, Vector2.Right, 0f);
            QueueFree();
        }
    }
}
