using System.Linq;
using Godot;

namespace GameHub.Survivor
{
    public partial class Necromancer : SurvivorEnemyBase
    {
        private const float DeathMemorySeconds = 20f;
        private const float SummonRadius = 28f;
        private const float FallbackSpread = 70f;

        private static readonly Color SummonColor = new(0.45f, 1f, 0.5f);

        [Export] private SurvivorEnemyDefinition? skeleton;
        [Export] private float speed = 50f;
        [Export] private float preferredMinimum = 280f;
        [Export] private float preferredMaximum = 380f;
        [Export] private float raiseInterval = 5f;
        [Export] private float raiseRadius = 420f;
        [Export] private int raiseCount = 3;
        [Export] private float warning = 0.8f;

        private float cooldown;

        protected override bool ValidateArchetypeConfiguration()
        {
            return skeleton != null && speed > 0f && preferredMaximum > preferredMinimum && raiseInterval > warning &&
                   raiseRadius > 0f && raiseCount > 0 && warning >= SurvivorTelegraphField.MinimumWarning;
        }

        protected override void OnSpawned()
        {
            cooldown = raiseInterval * 0.5f;
        }

        protected override Vector2 Steer(float deltaTime)
        {
            cooldown -= deltaTime;
            if (cooldown <= 0f && !Statuses.BlocksAttacks && Manager != null)
            {
                cooldown = raiseInterval;
                Raise(Manager);
            }

            return KeepRange(preferredMinimum, preferredMaximum, speed);
        }

        private void Raise(SurvivorGameManager manager)
        {
            Vector2[] spots = manager.RecentDeathsNear(GlobalPosition, raiseRadius, DeathMemorySeconds).Take(raiseCount).ToArray();
            if (spots.Length == 0)
            {
                spots = new Vector2[raiseCount];
                for (int i = 0; i < raiseCount; i++)
                    spots[i] = GlobalPosition + (Vector2.FromAngle(Mathf.Tau * i / raiseCount) * FallbackSpread);
            }

            SurvivorSounds.PlayAt(SurvivorSound.Summon, GlobalPosition);
            foreach (Vector2 spot in spots)
            {
                Vector2 point = SurvivorArena.ClampInside(spot, SummonRadius);
                SurvivorTelegraphField.Circle(point, SummonRadius, warning, SummonColor, () =>
                {
                    if (IsInstanceValid(this) && IsAlive)
                        manager.SpawnDirector.SpawnAtDeferred(skeleton!, point, point);
                });
            }
        }
    }
}
