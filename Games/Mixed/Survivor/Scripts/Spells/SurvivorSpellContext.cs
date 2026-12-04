using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorSpellContext
    {
        private readonly Node entityOwner;

        internal SurvivorSpellContext(
            SurvivorPlayerController caster,
            Node entityOwner,
            int damageBonus,
            int projectilePiercingBonus,
            float projectileSpeedMultiplier,
            float areaMultiplier)
        {
            Caster = caster;
            this.entityOwner = entityOwner;
            DamageBonus = damageBonus;
            ProjectilePiercingBonus = projectilePiercingBonus;
            ProjectileSpeedMultiplier = projectileSpeedMultiplier;
            AreaMultiplier = areaMultiplier;
        }

        public SurvivorPlayerController Caster { get; }

        public int DamageBonus { get; }

        public int ProjectilePiercingBonus { get; }

        public float ProjectileSpeedMultiplier { get; }

        public float AreaMultiplier { get; }

        public Vector2 DirectionToNearestEnemy()
        {
            Node2D? target = SurvivorTargeting.FindNearestEnemy(Caster);
            return target == null
                ? Caster.LookDirection
                : (target.GlobalPosition - Caster.GlobalPosition).Normalized();
        }

        public T SpawnRunEntity<T>(T entity, Vector2 globalPosition) where T : Node2D
        {
            RegisterRunEntity(entity);
            entityOwner.AddChild(entity);
            entity.GlobalPosition = globalPosition;
            return entity;
        }

        public T RegisterRunEntity<T>(T entity) where T : Node
        {
            entity.AddToGroup(SurvivorGameManager.RunEntityGroup);
            return entity;
        }
    }
}
