using System;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorProjectile : Area2D
    {
        [Export] private float speed = 620f;
        [Export] private float lifetime = 1.8f;
        [Export] private int damage = 2;

        protected Vector2 Direction { get; private set; } = Vector2.Right;

        protected float Speed => speed;

        private float timeLeft;

        public override void _Ready()
        {
            if (!float.IsFinite(speed) || speed <= 0f ||
                !float.IsFinite(lifetime) || lifetime <= 0f ||
                damage <= 0)
            {
                GD.PushError($"{nameof(SurvivorProjectile)} requires positive speed, lifetime, and damage.");
                SetPhysicsProcess(false);
                return;
            }

            timeLeft = lifetime;
            BodyEntered += OnBodyEntered;
        }

        public override void _PhysicsProcess(double delta)
        {
            GlobalPosition += Direction * speed * (float)delta;
            timeLeft -= (float)delta;
            if (timeLeft <= 0f)
                QueueFree();
        }

        public virtual void Initialize(Vector2 travelDirection)
        {
            if (!float.IsFinite(travelDirection.X) ||
                !float.IsFinite(travelDirection.Y) ||
                travelDirection.LengthSquared() <= 0f)
            {
                throw new ArgumentException("A projectile needs a finite, non-zero travel direction.", nameof(travelDirection));
            }

            Direction = travelDirection.Normalized();
        }

        protected virtual void OnBodyEntered(Node2D body)
        {
            if (!body.IsInGroup("SurvivorEnemies"))
                return;

            SurvivorHealth? health = body.GetNodeOrNull<SurvivorHealth>("Health");
            if (health == null)
                return;

            health.TakeDamage(damage);
            QueueFree();
        }
    }
}
