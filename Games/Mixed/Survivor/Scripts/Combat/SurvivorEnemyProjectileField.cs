using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorEnemyProjectileField : Node2D
    {
        private const int Capacity = 256;
        private const float PlayerRadius = 14f;
        private const float TrailLength = 0.05f;

        private readonly Projectile[] projectiles = new Projectile[Capacity];
        private SurvivorGameManager? manager;
        private SurvivorPlayerController? player;
        private int activeCount;
        private bool drawnEmpty = true;

        private static SurvivorEnemyProjectileField? Current { get; set; }

        public static void Spawn(Vector2 position, Vector2 velocity, int damage, float radius, Color color, float lifetime, float turnRate = 0f)
        {
            Current?.Add(position, velocity, damage, radius, color, lifetime, turnRate);
        }

        public void Initialize(SurvivorGameManager owner, SurvivorPlayerController target)
        {
            manager = owner;
            player = target;
        }

        public override void _EnterTree()
        {
            Current = this;
            ZIndex = 8;
        }

        public override void _ExitTree()
        {
            if (Current == this)
                Current = null;
        }

        public void Clear()
        {
            for (int i = 0; i < Capacity; i++)
                projectiles[i].Active = false;

            activeCount = 0;
            QueueRedraw();
        }

        public override void _PhysicsProcess(double delta)
        {
            if (manager?.IsPlaying != true || player == null)
                return;

            float deltaTime = (float)delta;
            Vector2 target = player.GlobalPosition;
            activeCount = 0;
            for (int i = 0; i < Capacity; i++)
            {
                ref Projectile projectile = ref projectiles[i];
                if (!projectile.Active)
                    continue;

                if (projectile.TurnRate > 0f)
                {
                    float angle = projectile.Velocity.Angle();
                    float wanted = (target - projectile.Position).Angle();
                    projectile.Velocity = Vector2.FromAngle(Mathf.RotateToward(angle, wanted, projectile.TurnRate * deltaTime)) * projectile.Velocity.Length();
                }

                projectile.Position += projectile.Velocity * deltaTime;
                projectile.Remaining -= deltaTime;
                float reach = projectile.Radius + PlayerRadius;
                if (projectile.Position.DistanceSquaredTo(target) <= reach * reach)
                {
                    projectile.Active = false;
                    manager.DamagePlayer(projectile.Damage, projectile.Position);
                    continue;
                }

                if (projectile.Remaining <= 0f || SurvivorArena.ClampInside(projectile.Position, 0f) != projectile.Position)
                {
                    projectile.Active = false;
                    continue;
                }

                activeCount++;
            }
        }

        public override void _Process(double delta)
        {
            if (activeCount > 0)
            {
                drawnEmpty = false;
                QueueRedraw();
            }
            else if (!drawnEmpty)
            {
                drawnEmpty = true;
                QueueRedraw();
            }
        }

        public override void _Draw()
        {
            for (int i = 0; i < Capacity; i++)
            {
                ref Projectile projectile = ref projectiles[i];
                if (!projectile.Active)
                    continue;

                DrawLine(projectile.Position - (projectile.Velocity * TrailLength), projectile.Position, new Color(projectile.Color, 0.45f), projectile.Radius);
                DrawCircle(projectile.Position, projectile.Radius, projectile.Color);
                DrawCircle(projectile.Position, projectile.Radius * 0.45f, Colors.White);
            }
        }

        private void Add(Vector2 position, Vector2 velocity, int damage, float radius, Color color, float lifetime, float turnRate)
        {
            int slot = 0;
            float shortest = float.PositiveInfinity;
            for (int i = 0; i < Capacity; i++)
            {
                if (!projectiles[i].Active)
                {
                    slot = i;
                    break;
                }

                if (projectiles[i].Remaining < shortest)
                {
                    slot = i;
                    shortest = projectiles[i].Remaining;
                }
            }

            projectiles[slot] = new Projectile
            {
                Active = true,
                Position = position,
                Velocity = velocity,
                Damage = damage,
                Radius = radius,
                Color = color,
                Remaining = lifetime,
                TurnRate = turnRate,
            };
            activeCount++;
        }

        private struct Projectile
        {
            public bool Active;
            public Vector2 Position;
            public Vector2 Velocity;
            public int Damage;
            public float Radius;
            public Color Color;
            public float Remaining;
            public float TurnRate;
        }
    }
}
