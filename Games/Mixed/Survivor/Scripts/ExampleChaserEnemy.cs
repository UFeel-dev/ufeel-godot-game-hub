using System;
using Godot;

namespace GameHub.Survivor
{
    public partial class ExampleChaserEnemy : CharacterBody2D, ISurvivorDamageable
    {
        [Export] private float speed = 90f;
        [Export] private float damageInterval = 1f;
        [Export] private SurvivorHealth health = null!;

        private SurvivorPlayerController? target;
        private float damageCooldown;

        public override void _Ready()
        {
            if (health == null || speed <= 0f || damageInterval <= 0f)
            {
                GD.PushError($"{nameof(ExampleChaserEnemy)} needs a health component, positive speed, and positive damage interval.");
                SetPhysicsProcess(false);
                return;
            }

            health.Depleted += OnDepleted;
        }

        public override void _ExitTree()
        {
            if (health != null)
                health.Depleted -= OnDepleted;
        }

        public void TakeDamage(int amount)
        {
            health.TakeDamage(amount);
        }

        public override void _PhysicsProcess(double delta)
        {
            SurvivorGameManager? manager = GetTree().GetFirstNodeInGroup(SurvivorGameManager.ManagerGroup) as SurvivorGameManager;
            if (manager == null || !manager.IsPlaying)
                return;

            target ??= GetTree().GetFirstNodeInGroup(SurvivorPlayerController.PlayerGroup) as SurvivorPlayerController;
            if (target == null)
                return;

            damageCooldown = Math.Max(0f, damageCooldown - (float)delta);
            Vector2 direction = target.GlobalPosition - GlobalPosition;
            Velocity = direction.LengthSquared() < 1f ? Vector2.Zero : direction.Normalized() * speed;
            MoveAndSlide();

            if (damageCooldown > 0f)
                return;

            for (int i = 0; i < GetSlideCollisionCount(); i++)
            {
                if (GetSlideCollision(i).GetCollider() is not SurvivorPlayerController)
                    continue;

                manager.DamagePlayer(1);
                damageCooldown = damageInterval;
                return;
            }
        }

        private void OnDepleted()
        {
            SurvivorGameManager? manager = GetTree().GetFirstNodeInGroup(SurvivorGameManager.ManagerGroup) as SurvivorGameManager;
            manager?.RegisterEnemyDefeated();
            QueueFree();
        }
    }
}
