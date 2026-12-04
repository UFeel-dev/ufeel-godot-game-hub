using System.Collections.Generic;
using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorGlobalStatusSpellEffect : SurvivorSpellEffect
    {
        private static readonly List<SurvivorEnemyBase> Targets = new();

        [Export] private SurvivorStatus? status;
        [Export] private SurvivorHit? hit;
        [Export(PropertyHint.Range, "0,5000,10")] private float radius = 900f;
        [Export] private Color flash = new(0.7f, 0.9f, 1f);

        public override bool DealsDamage => hit?.DealsDamage == true || status?.DealsDamage == true;

        public override string? ValidationError()
        {
            if ((status == null && hit == null) || !SurvivorValidation.IsPositive(radius))
                return "global status effect needs a status or a hit and a positive radius";

            return status?.ValidationError() ?? hit?.ValidationError();
        }

        public override bool Cast(SurvivorSpellContext context)
        {
            Vector2 center = context.Caster.GlobalPosition;
            float reach = radius * context.AreaMultiplier;
            SurvivorBurst.Spawn(center, reach, flash, 0.6f);
            SurvivorTargeting.EnemiesWithin(center, reach, Targets);
            foreach (SurvivorEnemyBase enemy in Targets)
            {
                if (!enemy.IsAlive)
                    continue;

                if (status != null)
                    enemy.ApplyStatus(status, context.EffectMultiplier, context.DamageMultiplier, context.SpellId);

                hit?.Apply(context, enemy, center);
            }

            return true;
        }
    }
}
