using System;
using Godot;

namespace GameHub.Survivor
{
    public abstract partial class SurvivorEnemyBase : CharacterBody2D
    {
        private const float RepulsionDeceleration = 1800f;
        private const float MaximumRepulsionSpeed = 1000f;
        private const float MovingSpeedThreshold = 10f;
        private const float StatusRingWidth = 3f;
        private const float ConfusedRetargetInterval = 0.5f;
        private const float DefaultBodyRadius = 16f;

        [Export] private SurvivorHealth health = null!;
        [Export(PropertyHint.Range, "1,100,1,or_greater")] private int experienceReward = 1;
        [Export(PropertyHint.Range, "1,20,1,or_greater")] private int contactDamage = 1;
        [Export(PropertyHint.Range, "1,200,1,or_greater")] private float contactDamageRadius = 36f;
        [Export(PropertyHint.Range, "0.1,10,0.05,or_greater")] private float contactDamageInterval = 1f;
        [Export(PropertyHint.Range, "0,20,1,or_greater")] private int armor;
        [Export(PropertyHint.Range, "1,200,1,or_greater")] private float statusRingRadius = 22f;
        [Export(PropertyHint.Range, "0,1,0.05")] private float knockbackResistance;

        private Vector2 repulsionVelocity;
        private Vector2 pullVelocity;
        private Vector2 movedVelocity;
        private float contactDamageCooldown;
        private Color? statusRingColor;
        private SurvivorEnemyBase? confusedTarget;
        private float confusedRetargetTimer;
        private int scaledContactDamage = 1;
        private float speedScale = 1f;
        private float damageScale = 1f;

        public SurvivorStatusEffects Statuses { get; } = new();

        public bool IsAlive => health.CurrentHealth > 0;

        public SurvivorEnemyDefinition? Definition { get; private set; }

        public int MaxHealth => health.MaxHealth;

        public bool IsHurt => IsAlive && health.CurrentHealth < health.MaxHealth;

        protected int BonusExperience { get; set; }

        internal int RegistryIndex { get; set; } = -1;

        public bool IsMoving => movedVelocity.LengthSquared() > MovingSpeedThreshold * MovingSpeedThreshold;

        public float BodyRadius { get; private set; } = DefaultBodyRadius;

        internal Vector2 SeparationVelocity { get; set; }

        protected SurvivorGameManager? Manager { get; private set; }

        protected SurvivorPlayerController? Player { get; private set; }

        /// <summary>Gets the node the enemy moves toward and attacks: the player unless a decoy or a status redirects it.</summary>
        protected Node2D Target { get; private set; } = null!;

        public override void _Ready()
        {
            Manager = GetTree().GetFirstNodeInGroup(SurvivorGameManager.ManagerGroup) as SurvivorGameManager;
            Player = GetTree().GetFirstNodeInGroup(SurvivorPlayerController.PlayerGroup) as SurvivorPlayerController;
            if (health == null || Manager == null || Player == null || experienceReward <= 0 || contactDamage <= 0 ||
                !float.IsFinite(contactDamageRadius) || contactDamageRadius <= 0f ||
                !float.IsFinite(contactDamageInterval) || contactDamageInterval <= 0f || armor < 0 ||
                !float.IsFinite(statusRingRadius) || statusRingRadius <= 0f ||
                !ValidateArchetypeConfiguration())
            {
                GD.PushError($"{GetType().Name} needs valid health, player, manager, combat, and archetype settings.");
                SetPhysicsProcess(false);
                return;
            }

            Target = Player;
            scaledContactDamage = contactDamage;
            CollisionMask = 0;
            BodyRadius = ReadBodyRadius();
            health.Depleted += OnDepleted;
        }

        public void Configure(SurvivorEnemyDefinition definition, SurvivorEnemyScaling scaling)
        {
            Definition = definition;
            health.ScaleMaximum(scaling.Health);
            damageScale = scaling.Damage;
            scaledContactDamage = ScaledDamage(contactDamage);
            speedScale = scaling.Speed;
            OnSpawned();
        }

        public override void _EnterTree()
        {
            SurvivorEnemyRegistry.Current?.Register(this);
        }

        public override void _ExitTree()
        {
            SurvivorEnemyRegistry.Current?.Unregister(this);
            if (health != null)
                health.Depleted -= OnDepleted;
        }

        public override void _PhysicsProcess(double delta)
        {
            if (Manager?.IsPlaying != true || Player == null || !GodotObject.IsInstanceValid(Player))
                return;

            float deltaTime = (float)delta;
            Statuses.Tick(this, deltaTime);
            if (!IsAlive)
                return;

            if (!Statuses.BlocksRegeneration)
                health.Regenerate(deltaTime);

            Target = ResolveTarget(deltaTime);
            movedVelocity = (Steer(deltaTime) * Statuses.MoveSpeedMultiplier * speedScale) + repulsionVelocity + pullVelocity + SeparationVelocity;
            GlobalPosition = SurvivorArena.ClampInside(GlobalPosition + (movedVelocity * deltaTime), BodyRadius);
            repulsionVelocity = repulsionVelocity.MoveToward(Vector2.Zero, RepulsionDeceleration * deltaTime);
            pullVelocity = Vector2.Zero;
            ResolveContactDamage(deltaTime);
            UpdateStatusRing();
        }

        public override void _Draw()
        {
            if (statusRingColor is Color color)
                DrawArc(Vector2.Zero, statusRingRadius, 0f, Mathf.Tau, 32, color, StatusRingWidth, true);
        }

        public void ApplyStatus(SurvivorStatus status, float durationScale = 1f, float damageMultiplier = 1f, string? source = null)
        {
            SurvivorEnemyTier tier = Definition?.Tier ?? SurvivorEnemyTier.Fodder;
            float resistance = SurvivorStatusResistance.For(tier, status.Kind);
            if (IsAlive && resistance > 0f)
                Statuses.Apply(status, durationScale * resistance, damageMultiplier, source, tier != SurvivorEnemyTier.Boss);
        }

        public int TakeDamage(int amount, bool critical = false, SurvivorSound? sound = SurvivorSound.EnemyHit, string? source = null, Vector2? origin = null)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
            if (!IsAlive)
                return 0;

            int effectiveArmor = Math.Max(0, armor - Statuses.ArmorReduction);
            int damage = ModifyIncomingDamage(Mathf.CeilToInt(amount * Statuses.DamageTakenMultiplier) - effectiveArmor, origin);
            SurvivorSound? played = critical ? SurvivorSound.EnemyCritical : sound;
            if (played.HasValue)
                SurvivorSounds.PlayAt(played.Value, GlobalPosition);

            int dealt = health.TakeDamage(Math.Max(1, damage));
            if (dealt > 0)
                SurvivorFloatingText.Damage(GetInstanceId(), GlobalPosition, dealt, critical);

            if (source != null && dealt > 0)
                Manager?.SpellStats.RecordDamage(source, dealt, !IsAlive);

            return dealt;
        }

        public void RepulseFrom(Vector2 origin, float strength)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(strength);

            Vector2 direction = GlobalPosition - origin;
            if (direction.LengthSquared() <= 0f)
                direction = Vector2.Up;

            repulsionVelocity = (repulsionVelocity + (direction.Normalized() * strength * (1f - knockbackResistance)))
                .LimitLength(MaximumRepulsionSpeed);
        }

        /// <summary>Throws the enemy toward a point with the speed that makes it stop there.</summary>
        public void LaunchToward(Vector2 destination)
        {
            Vector2 toDestination = destination - GlobalPosition;
            float speed = Mathf.Sqrt(2f * RepulsionDeceleration * toDestination.Length());
            repulsionVelocity = toDestination.Normalized() * Mathf.Min(speed, MaximumRepulsionSpeed) * (1f - knockbackResistance);
        }

        public void Pull(Vector2 velocity)
        {
            pullVelocity += velocity * (1f - knockbackResistance);
        }

        /// <summary>Gets the velocity the archetype wants this frame, before statuses and external forces.</summary>
        protected abstract Vector2 Steer(float deltaTime);

        protected virtual bool ValidateArchetypeConfiguration()
        {
            return true;
        }

        protected virtual void OnSpawned()
        {
        }

        protected virtual void OnDeath()
        {
        }

        protected virtual int ModifyIncomingDamage(int damage, Vector2? origin)
        {
            return damage;
        }

        public void Heal(int amount)
        {
            if (IsAlive && amount > 0)
                health.Heal(amount);
        }

        protected Vector2 KeepRange(float minimum, float maximum, float speed)
        {
            Vector2 toTarget = Target.GlobalPosition - GlobalPosition;
            float distance = toTarget.Length();
            if (distance <= 0.01f)
                return Vector2.Zero;

            if (distance > maximum)
                return toTarget / distance * speed;

            return distance < minimum ? -toTarget / distance * speed : toTarget.Orthogonal() / distance * speed * 0.35f;
        }

        protected void Despawn()
        {
            SurvivorEnemyRegistry.Current?.Unregister(this);
            Visible = false;
            CollisionLayer = 0;
            SetPhysicsProcess(false);
            QueueFree();
        }

        protected int ScaledDamage(int baseDamage)
        {
            return Math.Max(1, (int)MathF.Round(baseDamage * damageScale));
        }

        private Node2D ResolveTarget(float deltaTime)
        {
            SurvivorEnemyTarget? targetOverride = Statuses.TargetOverride;
            if (targetOverride == SurvivorEnemyTarget.NearestEnemy)
            {
                confusedRetargetTimer -= deltaTime;
                if (confusedRetargetTimer <= 0f || confusedTarget is not { IsAlive: true, RegistryIndex: >= 0 })
                {
                    confusedRetargetTimer = ConfusedRetargetInterval;
                    confusedTarget = SurvivorTargeting.FindNearestEnemy(GlobalPosition, float.PositiveInfinity, enemy => enemy != this);
                }

                return confusedTarget ?? (Node2D)Player!;
            }

            confusedTarget = null;
            return targetOverride == null
                ? SurvivorEnemyRegistry.Current?.FindAttractingDecoy(GlobalPosition) ?? (Node2D)Player!
                : Player!;
        }

        private float ReadBodyRadius()
        {
            foreach (Node child in GetChildren())
            {
                if (child is CollisionShape2D { Shape: CircleShape2D circle } shape)
                    return circle.Radius * Mathf.Abs(shape.GlobalScale.X);
            }

            return DefaultBodyRadius;
        }

        private void ResolveContactDamage(float deltaTime)
        {
            contactDamageCooldown = Mathf.Max(0f, contactDamageCooldown - deltaTime);
            if (contactDamageCooldown > 0f || Statuses.BlocksAttacks ||
                GlobalPosition.DistanceSquaredTo(Target.GlobalPosition) > contactDamageRadius * contactDamageRadius)
            {
                return;
            }

            contactDamageCooldown = contactDamageInterval;
            if (Target is SurvivorEnemyBase enemy)
                enemy.TakeDamage(scaledContactDamage);
            else if (Target is SurvivorDecoy decoy)
                decoy.TakeHit(scaledContactDamage);
            else
                Manager!.DamagePlayer(scaledContactDamage, GlobalPosition);
        }

        private void UpdateStatusRing()
        {
            Color? color = Statuses.Tint;
            if (color == statusRingColor)
                return;

            statusRingColor = color;
            QueueRedraw();
        }

        private void OnDepleted()
        {
            SurvivorEnemyRegistry.Current?.Unregister(this);
            Visible = false;
            CollisionLayer = 0;
            SetPhysicsProcess(false);
            OnDeath();
            Manager?.EnqueueDeath(GlobalPosition, experienceReward + BonusExperience, Definition?.DeathSound ?? SurvivorSound.EnemyDeath);
            QueueFree();
        }
    }
}
