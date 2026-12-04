using System;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorProjectile : Area2D
    {
        private SurvivorSpellContext context = null!;
        private SurvivorHit hit = null!;
        private Vector2 velocity;
        private float timeLeft;
        private int hitsLeft;

        public override void _Ready()
        {
            BodyEntered += OnBodyEntered;
        }

        public override void _PhysicsProcess(double delta)
        {
            if (context.IsPaused)
                return;

            GlobalPosition += velocity * (float)delta;
            timeLeft -= (float)delta;
            if (timeLeft <= 0f)
                QueueFree();
        }

        public void Initialize(
            SurvivorSpellContext context,
            SurvivorHit hit,
            Vector2 travelDirection,
            float speed,
            float lifetime,
            int maxHits)
        {
            if (!float.IsFinite(travelDirection.X) ||
                !float.IsFinite(travelDirection.Y) ||
                travelDirection.LengthSquared() <= 0f)
            {
                throw new ArgumentException("A projectile needs a finite, non-zero travel direction.", nameof(travelDirection));
            }

            this.context = context;
            this.hit = hit;
            velocity = travelDirection.Normalized() * speed;
            timeLeft = lifetime;
            hitsLeft = maxHits;
            Rotation = velocity.Angle();
        }

        private void OnBodyEntered(Node2D body)
        {
            if (hitsLeft == 0 || body is not SurvivorEnemyBase enemy)
                return;

            hit.Apply(context, enemy, GlobalPosition);
            hitsLeft--;
            if (hitsLeft == 0)
                QueueFree();
        }
    }
}
