using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorSpellContext
    {
        private readonly Node entityOwner;

        internal SurvivorSpellContext(SurvivorPlayerController caster, Node entityOwner, int damageBonus)
        {
            Caster = caster;
            this.entityOwner = entityOwner;
            DamageBonus = damageBonus;
        }

        public SurvivorPlayerController Caster { get; }

        public int DamageBonus { get; }

        public Vector2 DirectionToNearestEnemy()
        {
            float nearestDistanceSquared = float.PositiveInfinity;
            Vector2 nearestDirection = Caster.LookDirection;

            foreach (Node candidate in Caster.GetTree().GetNodesInGroup(SurvivorGameManager.EnemyGroup))
            {
                if (!GodotObject.IsInstanceValid(candidate) ||
                    candidate is not Node2D target ||
                    candidate is not ISurvivorDamageable)
                {
                    continue;
                }

                Vector2 direction = target.GlobalPosition - Caster.GlobalPosition;
                float distanceSquared = direction.LengthSquared();
                if (distanceSquared <= 0f || distanceSquared >= nearestDistanceSquared)
                    continue;

                nearestDistanceSquared = distanceSquared;
                nearestDirection = direction.Normalized();
            }

            return nearestDirection;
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
