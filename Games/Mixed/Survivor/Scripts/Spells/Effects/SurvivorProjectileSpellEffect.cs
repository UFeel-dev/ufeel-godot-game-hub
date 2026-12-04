using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorProjectileSpellEffect : SurvivorSpellEffect
    {
        [Export] private PackedScene? projectileScene;
        [Export(PropertyHint.Range, "0,200,1,or_greater")] private float spawnOffset = 26f;
        [Export(PropertyHint.Range, "0,3000,1,or_greater")] private float autoAimRange = 700f;
        [Export(PropertyHint.Range, "1,3000,1,or_greater")] private float speed = 620f;
        [Export(PropertyHint.Range, "0.1,10,0.1,or_greater")] private float lifetime = 1.8f;
        [Export(PropertyHint.Range, "1,50,1,or_greater")] private int maxHits = 1;
        [Export] private SurvivorHit? hit;

        public override bool DealsDamage => hit?.DealsDamage == true;

        public override string? ValidationError()
        {
            if (projectileScene == null || hit == null)
                return "projectile effect needs a projectile scene and a hit";

            if (!SurvivorValidation.IsNonNegative(spawnOffset) ||
                !SurvivorValidation.IsNonNegative(autoAimRange) ||
                !SurvivorValidation.IsPositive(speed) ||
                !SurvivorValidation.IsPositive(lifetime) ||
                maxHits <= 0)
            {
                return "projectile effect needs a non-negative spawn offset and auto-aim range, and a positive speed, lifetime, and hit count";
            }

            return hit.ValidationError();
        }

        public override bool Cast(SurvivorSpellContext context)
        {
            SurvivorProjectile? projectile = SurvivorSpellContext.Instantiate<SurvivorProjectile>(projectileScene!);
            if (projectile == null)
                return false;

            Vector2 direction = context.AimDirection(autoAimRange);
            projectile.Initialize(
                context,
                hit!,
                direction,
                speed * context.ProjectileSpeedMultiplier,
                lifetime,
                maxHits + context.ProjectilePiercingBonus);
            context.SpawnRunEntity(projectile, context.Caster.GlobalPosition + (direction * spawnOffset));
            return true;
        }
    }
}
