using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorLifeStealHitEffect : SurvivorHitEffect
    {
        [Export(PropertyHint.Range, "0.01,1,0.01,or_greater")] private float healingPerDamage = 0.25f;

        public override string? ValidationError()
        {
            return SurvivorValidation.IsPositive(healingPerDamage)
                ? null
                : "life steal healing per damage must be finite and positive";
        }

        public override void Apply(SurvivorHitInfo hit)
        {
            if (hit.DamageDealt <= 0)
                return;

            hit.Context.HealCaster(hit.DamageDealt * healingPerDamage);
            SurvivorSounds.Play(SurvivorSound.Drain);
        }
    }
}
