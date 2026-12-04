using Godot;

namespace GameHub.Survivor
{
    /// <summary>Applies a status to every living enemy at once and shows a time warp around the caster for its duration.</summary>
    [GlobalClass]
    public partial class SurvivorSlowTimeSpellEffect : SurvivorSpellEffect
    {
        [Export] private SurvivorStatus? status;
        [Export] private PackedScene? warpScene;

        public override bool DealsDamage => false;

        public override string? ValidationError()
        {
            return status == null || warpScene == null ? "slow time effect needs a status and a warp scene" : status.ValidationError();
        }

        public override bool Cast(SurvivorSpellContext context)
        {
            SurvivorTimeWarp? warp = SurvivorSpellContext.Instantiate<SurvivorTimeWarp>(warpScene!);
            if (warp == null)
                return false;

            if (SurvivorEnemyRegistry.Current is SurvivorEnemyRegistry registry)
            {
                foreach (SurvivorEnemyBase enemy in registry.Enemies)
                {
                    if (enemy.IsAlive)
                        enemy.ApplyStatus(status!, context.EffectMultiplier, context.DamageMultiplier, context.SpellId);
                }
            }

            warp.Initialize(context.Caster, status!.Duration);
            context.SpawnRunEntity(warp, context.Caster.GlobalPosition);
            return true;
        }
    }
}
