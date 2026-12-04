using Godot;

namespace GameHub.Survivor
{
    public partial class GroveWarden : SurvivorBossBase
    {
        private static readonly Color SlamColor = new(0.55f, 0.95f, 0.35f);
        private static readonly Color ChargeColor = new(1f, 0.6f, 0.25f);

        [Export] private SurvivorEnemyDefinition? minion;
        [Export] private float speed = 70f;
        [Export] private float attackRange = 650f;
        [Export] private float slamRadius = 110f;
        [Export] private float slamWarning = 1f;
        [Export] private int slamDamage = 2;
        [Export] private int summonCount = 4;
        [Export] private float summonDistance = 90f;
        [Export] private float chargeLength = 520f;
        [Export] private float chargeWidth = 80f;
        [Export] private float chargeWarning = 0.9f;
        [Export] private float chargeSpeed = 1100f;
        [Export] private int chargeDamage = 2;

        private float attackTimer = 2f;
        private int attackCount;
        private bool busy;
        private Vector2 chargeVelocity;
        private float chargeTime;

        protected override bool ValidateArchetypeConfiguration()
        {
            return minion != null && speed > 0f && attackRange > 0f && slamRadius > 0f && slamDamage > 0 && summonCount > 0 && chargeLength > 0f &&
                   chargeWidth > 0f && chargeSpeed > 0f && chargeDamage > 0 &&
                   slamWarning >= SurvivorTelegraphField.MinimumWarning && chargeWarning >= SurvivorTelegraphField.MinimumWarning;
        }

        protected override Vector2 SteerBoss(float deltaTime)
        {
            if (chargeTime > 0f)
            {
                chargeTime -= deltaTime;
                return chargeVelocity;
            }

            Vector2 toTarget = Target.GlobalPosition - GlobalPosition;
            if (busy || IsInvulnerable)
                return Vector2.Zero;

            attackTimer -= deltaTime;
            if (attackTimer <= 0f && Manager != null && toTarget.LengthSquared() < attackRange * attackRange)
            {
                StartAttack(Manager);
                return Vector2.Zero;
            }

            return toTarget.LengthSquared() < 1f ? Vector2.Zero : toTarget.Normalized() * speed;
        }

        private void StartAttack(SurvivorGameManager manager)
        {
            busy = true;
            attackCount++;
            if (Phase >= 2 && attackCount % 2 == 0)
                Charge(manager);
            else if (Phase >= 1 && attackCount % 3 == 0)
                Summon(manager);
            else
                Slam(manager);
        }

        private void Finish(float pause)
        {
            busy = false;
            attackTimer = pause * (Phase >= 2 ? 0.75f : 1f);
        }

        private void Slam(SurvivorGameManager manager)
        {
            Vector2 target = Target.GlobalPosition;
            int damage = ScaledDamage(slamDamage);
            SurvivorTelegraphField.Circle(target, slamRadius, slamWarning, SlamColor, () =>
            {
                SurvivorSounds.PlayAt(SurvivorSound.ImpactQuake, target);
                SurvivorAreaAttack.Strike(manager, target, slamRadius, damage, SlamColor, false);
                if (IsInstanceValid(this))
                    Finish(2.6f);
            });
        }

        private void Summon(SurvivorGameManager manager)
        {
            SurvivorSounds.PlayAt(SurvivorSound.Summon, GlobalPosition);
            for (int i = 0; i < summonCount; i++)
            {
                Vector2 point = SurvivorArena.ClampInside(GlobalPosition + (Vector2.FromAngle(Mathf.Tau * i / summonCount) * summonDistance), 40f);
                bool last = i == summonCount - 1;
                SurvivorTelegraphField.Circle(point, 30f, 0.8f, SlamColor, () =>
                {
                    if (!IsInstanceValid(this) || !IsAlive)
                        return;

                    manager.SpawnDirector.SpawnAtDeferred(minion!, point, point);
                    if (last)
                        Finish(2f);
                });
            }
        }

        private void Charge(SurvivorGameManager manager)
        {
            Vector2 from = GlobalPosition;
            Vector2 direction = (Target.GlobalPosition - from).Normalized();
            Vector2 to = SurvivorArena.ClampInside(from + (direction * chargeLength), BodyRadius);
            int damage = ScaledDamage(chargeDamage);
            SurvivorTelegraphField.Line(from, to, chargeWidth, chargeWarning, ChargeColor, () =>
            {
                if (!IsInstanceValid(this) || !IsAlive)
                    return;

                SurvivorSounds.Play(SurvivorSound.CastDash);
                SurvivorAreaAttack.Line(manager, from, to, chargeWidth, damage, ChargeColor);
                chargeVelocity = (to - GlobalPosition).Normalized() * chargeSpeed;
                chargeTime = (to - GlobalPosition).Length() / chargeSpeed;
                Finish(2.2f);
            });
        }
    }
}
