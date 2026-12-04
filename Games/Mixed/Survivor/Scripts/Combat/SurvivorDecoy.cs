using Godot;

namespace GameHub.Survivor
{
    /// <summary>A copy of the player that draws nearby enemies, takes their hits, and explodes when it expires or breaks.</summary>
    public partial class SurvivorDecoy : Node2D
    {
        private const float FadeDuration = 0.2f;
        private const float HitFlashDuration = 0.12f;

        private SurvivorSpellContext context = null!;
        private SurvivorStrikeSpellEffect? explosion;
        private float timeLeft;
        private float duration;
        private int healthLeft;
        private float attractRadius;
        private float hitFlashRemaining;

        public bool IsAttracting => healthLeft > 0;

        public float AttractRadius => attractRadius;

        public override void _EnterTree()
        {
            SurvivorEnemyRegistry.Current?.RegisterDecoy(this);
        }

        public override void _ExitTree()
        {
            SurvivorEnemyRegistry.Current?.UnregisterDecoy(this);
        }

        public void Initialize(SurvivorSpellContext context, float duration, int health, float attractRadius, SurvivorStrikeSpellEffect? explosion)
        {
            this.context = context;
            this.duration = duration;
            this.explosion = explosion;
            this.attractRadius = attractRadius * context.AreaMultiplier;
            timeLeft = duration;
            healthLeft = health;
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
            SurvivorSounds.PlayAt(SurvivorSound.Explosion, GlobalPosition);
            explosion?.Spawn(context, GlobalPosition, Vector2.Right, 0f);
            QueueFree();
        }
    }
}
