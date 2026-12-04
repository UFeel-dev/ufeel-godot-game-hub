using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorProjectileSpellEffect : SurvivorSpellEffect
    {
        [Export] private PackedScene? projectileScene;

        [Export] private float spawnOffset = 26f;

        [Export] private bool autoAim = true;

        public override bool Cast(SurvivorSpellContext context)
        {
            if (projectileScene == null || !float.IsFinite(spawnOffset) || spawnOffset < 0f)
            {
                GD.PushError($"{nameof(SurvivorProjectileSpellEffect)} needs a projectile scene and a non-negative spawn offset.");
                return false;
            }

            Node projectileInstance = projectileScene.Instantiate();
            if (projectileInstance is not SurvivorProjectile projectile)
            {
                GD.PushError($"Projectile scene must have a {nameof(SurvivorProjectile)} root.");
                projectileInstance.Free();
                return false;
            }

            Vector2 direction = autoAim
                ? context.DirectionToNearestEnemy()
                : context.Caster.LookDirection;
            context.SpawnRunEntity(projectile, context.Caster.GlobalPosition + (direction * spawnOffset));
            projectile.Initialize(
                direction,
                context.DamageBonus,
                context.ProjectilePiercingBonus,
                context.ProjectileSpeedMultiplier);
            return true;
        }
    }
}
