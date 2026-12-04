using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorProjectileSpellEffect : SurvivorSpellEffect
    {
        [Export] private PackedScene? projectileScene;

        [Export] private float spawnOffset = 26f;

        public override bool Cast(SurvivorPlayerController caster)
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

            Node? parent = caster.GetParent();
            if (parent == null)
            {
                GD.PushError("The Survivor player has no parent to own spell projectiles.");
                projectile.Free();
                return false;
            }

            Vector2 direction = caster.LookDirection;
            parent.AddChild(projectile);
            projectile.GlobalPosition = caster.GlobalPosition + (direction * spawnOffset);
            projectile.Initialize(direction);
            return true;
        }
    }
}
