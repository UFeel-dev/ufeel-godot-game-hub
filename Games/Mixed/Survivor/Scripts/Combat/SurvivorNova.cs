using System;
using System.Collections.Generic;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorNova : Area2D
    {
        [Export(PropertyHint.Range, "1,1000,1,or_greater")] private float radius = 150f;
        [Export(PropertyHint.Range, "0.05,2,0.05,or_greater")] private float expandDuration = 0.24f;
        [Export(PropertyHint.Range, "0.1,3,0.1,or_greater")] private float lifetime = 0.5f;
        [Export(PropertyHint.Range, "100,2000,10,or_greater")] private float repulseStrength = 700f;

        private readonly HashSet<ulong> repulsedEnemies = new();
        private CollisionShape2D collisionShape = null!;
        private float elapsed;
        private float areaMultiplier = 1f;

        public void Initialize(float multiplier)
        {
            if (!float.IsFinite(multiplier) || multiplier <= 0f)
                throw new ArgumentOutOfRangeException(nameof(multiplier));

            areaMultiplier = multiplier;
        }

        public override void _Ready()
        {
            if (!float.IsFinite(radius) || radius <= 0f ||
                !float.IsFinite(expandDuration) || expandDuration <= 0f ||
                !float.IsFinite(lifetime) || lifetime < expandDuration ||
                !float.IsFinite(repulseStrength) || repulseStrength <= 0f)
            {
                GD.PushError($"{nameof(SurvivorNova)} requires positive radius, repulsion, and a valid expansion lifetime.");
                SetProcess(false);
                SetPhysicsProcess(false);
                return;
            }

            radius *= areaMultiplier;
            collisionShape = GetNode<CollisionShape2D>("Collision");
            collisionShape.Shape = new CircleShape2D { Radius = 0.1f };
            BodyEntered += OnBodyEntered;
        }

        public override void _Process(double delta)
        {
            elapsed += (float)delta;
            float radiusProgress = Mathf.Clamp(elapsed / expandDuration, 0f, 1f);
            if (collisionShape.Shape is CircleShape2D circle)
                circle.Radius = radius * radiusProgress;

            QueueRedraw();
            if (elapsed >= lifetime)
                QueueFree();
        }

        public override void _Draw()
        {
            float visibleRadius = radius * Mathf.Clamp(elapsed / expandDuration, 0f, 1f);
            float fade = 1f - Mathf.Clamp(elapsed / lifetime, 0f, 1f);
            Color color = new(0.35f, 0.72f, 1f, 0.65f * fade);
            DrawCircle(Vector2.Zero, visibleRadius * 0.78f, new Color(color, 0.14f));
            DrawArc(Vector2.Zero, visibleRadius, 0f, Mathf.Tau, 48, color, 5f, true);
        }

        private void OnBodyEntered(Node2D body)
        {
            if (!body.IsInGroup(SurvivorGameManager.EnemyGroup) ||
                body is not ISurvivorRepulsible repulsible ||
                !repulsedEnemies.Add(body.GetInstanceId()))
            {
                return;
            }

            repulsible.RepulseFrom(GlobalPosition, repulseStrength);
        }
    }
}
