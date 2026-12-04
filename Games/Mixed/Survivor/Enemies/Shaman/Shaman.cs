using System.Collections.Generic;
using Godot;

namespace GameHub.Survivor
{
    public partial class Shaman : SurvivorEnemyBase
    {
        private const float LinkSeconds = 0.45f;
        private const float HaloRadius = 24f;

        private static readonly Color LinkColor = new(1f, 0.45f, 0.85f, 0.85f);

        [Export] private float speed = 60f;
        [Export] private float preferredMinimum = 220f;
        [Export] private float preferredMaximum = 320f;
        [Export] private float healInterval = 3f;
        [Export] private float healRadius = 220f;
        [Export] private float healShare = 0.25f;

        private readonly List<SurvivorEnemyBase> nearby = new();
        private readonly List<Vector2> links = new();
        private float cooldown;
        private float linkTime;
        private float pulse;

        protected override bool ValidateArchetypeConfiguration()
        {
            return speed > 0f && preferredMaximum > preferredMinimum && healInterval > 0f && healRadius > 0f && healShare > 0f;
        }

        protected override void OnSpawned()
        {
            cooldown = healInterval;
        }

        protected override Vector2 Steer(float deltaTime)
        {
            pulse += deltaTime;
            linkTime = Mathf.Max(0f, linkTime - deltaTime);
            QueueRedraw();
            cooldown -= deltaTime;
            if (cooldown <= 0f && !Statuses.BlocksAttacks)
            {
                cooldown = healInterval;
                HealAllies();
            }

            return KeepRange(preferredMinimum, preferredMaximum, speed);
        }

        public override void _Draw()
        {
            base._Draw();
            float glow = 0.35f + (0.25f * Mathf.Sin(pulse * 4f));
            DrawArc(Vector2.Zero, HaloRadius, 0f, Mathf.Tau, 32, new Color(LinkColor, glow), 2f, true);
            if (linkTime <= 0f)
                return;

            Color color = new(LinkColor, LinkColor.A * (linkTime / LinkSeconds));
            foreach (Vector2 link in links)
                DrawLine(Vector2.Zero, link - GlobalPosition, color, 3f, true);
        }

        private void HealAllies()
        {
            SurvivorTargeting.EnemiesWithin(GlobalPosition, healRadius, nearby);
            links.Clear();
            foreach (SurvivorEnemyBase ally in nearby)
            {
                if (ally == this || !ally.IsHurt || ally is SurvivorBossBase)
                    continue;

                ally.Heal(Mathf.Max(1, Mathf.RoundToInt(ally.MaxHealth * healShare)));
                links.Add(ally.GlobalPosition);
            }

            if (links.Count == 0)
                return;

            linkTime = LinkSeconds;
            SurvivorSounds.PlayAt(SurvivorSound.EnemyHeal, GlobalPosition);
        }
    }
}
