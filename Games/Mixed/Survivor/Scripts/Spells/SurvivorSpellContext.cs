using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorSpellContext
    {
        private readonly Node entityOwner;

        internal SurvivorSpellContext(SurvivorPlayerController caster, Node entityOwner)
        {
            Caster = caster;
            this.entityOwner = entityOwner;
        }

        public SurvivorPlayerController Caster { get; }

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
