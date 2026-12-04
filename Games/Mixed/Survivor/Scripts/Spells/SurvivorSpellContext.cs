using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorSpellContext
    {
        private readonly SurvivorSpellController controller;
        private readonly Node entityOwner;

        internal SurvivorSpellContext(SurvivorSpellController controller, SurvivorPlayerController caster, Node entityOwner)
        {
            this.controller = controller;
            Caster = caster;
            this.entityOwner = entityOwner;
        }

        public SurvivorPlayerController Caster { get; }

        public int DamageBonus => controller.DamageBonus;

        public int ProjectilePiercingBonus => controller.ProjectilePiercingBonus;

        public float ProjectileSpeedMultiplier => controller.ProjectileSpeedMultiplier;

        public float AreaMultiplier => controller.AreaMultiplier;

        /// <summary>Gets whether the run is paused, for example while the player picks an upgrade.</summary>
        public bool IsPaused => controller.IsRunPaused;

        public SceneTree Tree => entityOwner.GetTree();

        public SurvivorEnemyBase? FindNearestEnemy(float range)
        {
            return range > 0f ? SurvivorTargeting.FindNearestEnemy(Tree, Caster.GlobalPosition, range) : null;
        }

        /// <summary>Gets the direction to the nearest enemy within range, or the look direction when there is none.</summary>
        public Vector2 AimDirection(float autoAimRange)
        {
            SurvivorEnemyBase? target = FindNearestEnemy(autoAimRange);
            Vector2 toTarget = target == null ? Vector2.Zero : target.GlobalPosition - Caster.GlobalPosition;
            return toTarget.LengthSquared() > 0f ? toTarget.Normalized() : Caster.LookDirection;
        }

        public static T? Instantiate<T>(PackedScene scene) where T : Node
        {
            Node instance = scene.Instantiate();
            if (instance is T entity)
                return entity;

            GD.PushError($"Scene '{scene.ResourcePath}' must have a {typeof(T).Name} root.");
            instance.Free();
            return null;
        }

        public T SpawnRunEntity<T>(T entity, Vector2 globalPosition) where T : Node2D
        {
            AddRunEntity(entity);
            entity.GlobalPosition = globalPosition;
            return entity;
        }

        public T AddRunEntity<T>(T entity) where T : Node
        {
            entity.AddToGroup(SurvivorGameManager.RunEntityGroup);
            entityOwner.AddChild(entity);
            return entity;
        }

        /// <summary>Heals the caster; fractions add up across hits until they make a whole point.</summary>
        public void HealCaster(float amount)
        {
            controller.HealPlayer(amount);
        }
    }
}
