using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorSpellContext
    {
        private const int CriticalMultiplier = 2;

        private readonly SurvivorSpellController controller;
        private readonly Node entityOwner;
        private readonly SurvivorRunStats stats;

        internal SurvivorSpellContext(
            SurvivorSpellController controller,
            SurvivorPlayerController caster,
            Node entityOwner,
            SurvivorRunStats stats,
            string spellId,
            float spellDamageMultiplier,
            float spellAreaMultiplier,
            float effectMultiplier,
            SurvivorSound? impactSound)
        {
            SpellId = spellId;
            EffectMultiplier = effectMultiplier;
            this.controller = controller;
            this.entityOwner = entityOwner;
            this.stats = stats;
            Caster = caster;
            DamageMultiplier = stats.DamageMultiplier * spellDamageMultiplier;
            AreaMultiplier = stats.AreaMultiplier * spellAreaMultiplier;
            ImpactSound = impactSound;
        }

        public SurvivorSound? ImpactSound { get; }

        public bool CanCast => controller.CanCastNow;

        public string SpellId { get; }

        public float EffectMultiplier { get; }

        public SurvivorPlayerController Caster { get; }

        public float DamageMultiplier { get; }

        public float AreaMultiplier { get; }

        public int ProjectilePiercingBonus => stats.ProjectilePiercing;

        public float ProjectileSpeedMultiplier => stats.ProjectileSpeedMultiplier;

        public SceneTree Tree => entityOwner.GetTree();

        public SurvivorEnemyBase? FindNearestEnemy(float range)
        {
            return range > 0f ? SurvivorTargeting.FindNearestThreat(Caster.GlobalPosition, range) : null;
        }

        /// <summary>Gets the direction to the nearest enemy within range, or the look direction when there is none.</summary>
        public Vector2 AimDirection(float autoAimRange)
        {
            SurvivorEnemyBase? target = FindNearestEnemy(autoAimRange);
            Vector2 toTarget = target == null ? Vector2.Zero : target.GlobalPosition - Caster.GlobalPosition;
            return toTarget.LengthSquared() > 0f ? toTarget.Normalized() : Caster.LookDirection;
        }

        public (int Damage, bool Critical) RollDamage(int baseDamage)
        {
            bool critical = GD.Randf() < stats.CriticalChance;
            int damage = ScaleDamage(baseDamage);
            return critical ? (damage * CriticalMultiplier, true) : (damage, false);
        }

        public SurvivorSpellContext Scaled(float damage, float area, SurvivorSound? impactSound)
        {
            return new SurvivorSpellContext(
                controller,
                Caster,
                entityOwner,
                stats,
                SpellId,
                DamageMultiplier / stats.DamageMultiplier * damage,
                AreaMultiplier / stats.AreaMultiplier * area,
                EffectMultiplier,
                impactSound ?? ImpactSound);
        }

        public int ScaleDamage(int baseDamage)
        {
            float scaled = baseDamage * DamageMultiplier;
            int whole = Mathf.FloorToInt(scaled);
            return GD.Randf() < scaled - whole ? whole + 1 : whole;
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

        /// <summary>Casts the last spell again without cooldown. Returns false when there is none or it cannot be cast now.</summary>
        public bool EchoLastSpell(float damageMultiplier)
        {
            return controller.EchoLastSpell(damageMultiplier);
        }

        /// <summary>Heals the caster. Fractions add up across hits until they make a whole point.</summary>
        public void HealCaster(float amount)
        {
            controller.HealPlayer(amount);
        }
    }
}
