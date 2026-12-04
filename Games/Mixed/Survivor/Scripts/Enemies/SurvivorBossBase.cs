using Godot;

namespace GameHub.Survivor
{
    public abstract partial class SurvivorBossBase : SurvivorEnemyBase
    {
        private static readonly Color InvulnerableTint = new(1f, 1f, 1f, 0.55f);

        [Export] private float introSeconds = 2f;
        [Export] private float phaseInvulnerability = 1f;
        [Export] private Godot.Collections.Array<float> phaseThresholds = new() { 0.66f, 0.33f };

        private float invulnerable;

        public int Phase { get; private set; }

        public float HealthRatio => MaxHealth <= 0 ? 0f : (float)CurrentHealth / MaxHealth;

        protected bool IsInvulnerable => invulnerable > 0f;

        protected sealed override void OnSpawned()
        {
            invulnerable = introSeconds;
            Phase = 0;
            SurvivorSounds.Play(SurvivorSound.BossRoar);
            OnBossSpawned();
        }

        protected sealed override Vector2 Steer(float deltaTime)
        {
            invulnerable = Mathf.Max(0f, invulnerable - deltaTime);
            Modulate = IsInvulnerable ? InvulnerableTint : Colors.White;
            while (Phase < phaseThresholds.Count && HealthRatio <= phaseThresholds[Phase])
            {
                Phase++;
                invulnerable = phaseInvulnerability;
                SurvivorSounds.Play(SurvivorSound.BossPhase);
                Manager?.AnnounceBossPhase(this);
                OnPhaseChanged(Phase);
            }

            return SteerBoss(deltaTime);
        }

        protected override int ModifyIncomingDamage(int damage, Vector2? origin)
        {
            return IsInvulnerable ? 0 : damage;
        }

        protected virtual void OnBossSpawned()
        {
        }

        protected virtual void OnPhaseChanged(int phase)
        {
        }

        protected abstract Vector2 SteerBoss(float deltaTime);
    }
}
