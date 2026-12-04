using System.Linq;
using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorHit : Resource
    {
        private const float CriticalShake = 0.15f;

        [Export(PropertyHint.Range, "0,100,1,or_greater")]
        public int Damage { get; set; }

        [Export(PropertyHint.Range, "0,1000,10,or_greater")]
        public float RepulseStrength { get; set; }

        [Export(PropertyHint.Range, "0,1,0.05")]
        public float ShakeStrength { get; set; }

        [Export] public Godot.Collections.Array<SurvivorStatus> Statuses { get; private set; } = new();

        [Export] public Godot.Collections.Array<SurvivorHitEffect> Effects { get; private set; } = new();

        public bool DealsDamage => Damage > 0 || Effects.Count > 0 || Statuses.Any(status => status?.DealsDamage == true);

        public string? ValidationError()
        {
            if (Damage < 0 || !SurvivorValidation.IsNonNegative(RepulseStrength) || !SurvivorValidation.IsNonNegative(ShakeStrength))
                return "hit damage, repulse strength, and shake strength must be non-negative";

            foreach (SurvivorStatus? status in Statuses)
            {
                string? error = status == null ? "hit contains an empty status" : status.ValidationError();
                if (error != null)
                    return error;
            }

            foreach (SurvivorHitEffect? effect in Effects)
            {
                string? error = effect == null ? "hit contains an empty effect" : effect.ValidationError();
                if (error != null)
                    return error;
            }

            return null;
        }

        public void Apply(SurvivorSpellContext context, SurvivorEnemyBase target, Vector2 origin)
        {
            int damageDealt = 0;
            if (Damage > 0)
            {
                (int damage, bool critical) = context.RollDamage(Damage);
                damageDealt = target.TakeDamage(damage, critical, context.ImpactSound ?? SurvivorSound.EnemyHit, context.SpellId, origin);
                if (critical)
                    context.Caster.Shake(CriticalShake);
            }

            if (RepulseStrength > 0f)
                target.RepulseFrom(origin, RepulseStrength);

            if (ShakeStrength > 0f)
                context.Caster.Shake(ShakeStrength);

            foreach (SurvivorStatus status in Statuses)
                target.ApplyStatus(status, context.EffectMultiplier, context.DamageMultiplier, context.SpellId);

            SurvivorHitInfo hit = new(context, target, damageDealt);
            foreach (SurvivorHitEffect effect in Effects)
                effect.Apply(hit);
        }
    }
}
