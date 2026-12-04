using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorHit : Resource
    {
        [Export(PropertyHint.Range, "0,100,1,or_greater")]
        public int Damage { get; set; }

        [Export(PropertyHint.Range, "0,1000,10,or_greater")]
        public float RepulseStrength { get; set; }

        [Export] public Godot.Collections.Array<SurvivorStatus> Statuses { get; private set; } = new();

        [Export] public Godot.Collections.Array<SurvivorHitEffect> Effects { get; private set; } = new();

        public string? ValidationError()
        {
            if (Damage < 0 || !float.IsFinite(RepulseStrength) || RepulseStrength < 0f)
                return "hit damage and repulse strength must be non-negative";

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
            int damageDealt = Damage > 0 ? target.TakeDamage(checked(Damage + context.DamageBonus)) : 0;
            if (RepulseStrength > 0f)
                target.RepulseFrom(origin, RepulseStrength);

            foreach (SurvivorStatus status in Statuses)
                target.Statuses.Apply(status);

            SurvivorHitInfo hit = new(context, target, damageDealt);
            foreach (SurvivorHitEffect effect in Effects)
                effect.Apply(hit);
        }
    }
}
