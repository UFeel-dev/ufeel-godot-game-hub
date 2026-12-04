using Godot;

namespace GameHub.Survivor
{
    public partial class ChargingBruteEnemy : SurvivorEnemyBase
    {
        private enum AttackState
        {
            Approach,
            Telegraph,
            Charge,
            Recover,
        }

        [Export] private float approachSpeed = 68f;
        [Export] private float chargeTriggerDistance = 250f;
        [Export] private float telegraphDuration = 0.8f;
        [Export] private float chargeSpeed = 430f;
        [Export] private float chargeDuration = 0.45f;
        [Export] private float recoveryDuration = 1.15f;
        [Export] private float damageInterval = 0.8f;

        private AttackState state;
        private Vector2 chargeDirection = Vector2.Right;
        private float stateTime;
        private float damageCooldown;

        protected override bool ValidateArchetypeConfiguration()
        {
            return float.IsFinite(approachSpeed) && approachSpeed > 0f &&
                   float.IsFinite(chargeTriggerDistance) && chargeTriggerDistance > 0f &&
                   float.IsFinite(telegraphDuration) && telegraphDuration > 0f &&
                   float.IsFinite(chargeSpeed) && chargeSpeed > approachSpeed &&
                   float.IsFinite(chargeDuration) && chargeDuration > 0f &&
                   float.IsFinite(recoveryDuration) && recoveryDuration > 0f &&
                   float.IsFinite(damageInterval) && damageInterval > 0f;
        }

        public override void _PhysicsProcess(double delta)
        {
            if (!CanAct)
                return;

            float step = (float)delta;
            Vector2 toPlayer = Target!.GlobalPosition - GlobalPosition;
            switch (state)
            {
                case AttackState.Approach:
                    Velocity = toPlayer.LengthSquared() <= chargeTriggerDistance * chargeTriggerDistance
                        ? Vector2.Zero
                        : toPlayer.Normalized() * approachSpeed;
                    MoveAndSlide();
                    if (toPlayer.LengthSquared() <= chargeTriggerDistance * chargeTriggerDistance)
                    {
                        chargeDirection = toPlayer.LengthSquared() > 0f ? toPlayer.Normalized() : Vector2.Right;
                        state = AttackState.Telegraph;
                        stateTime = telegraphDuration;
                        Modulate = new Color(1f, 0.8f, 0.32f);
                    }
                    break;

                case AttackState.Telegraph:
                    Velocity = Vector2.Zero;
                    stateTime -= step;
                    if (stateTime <= 0f)
                    {
                        state = AttackState.Charge;
                        stateTime = chargeDuration;
                        Modulate = new Color(1f, 0.36f, 0.18f);
                    }
                    break;

                case AttackState.Charge:
                    Velocity = chargeDirection * chargeSpeed;
                    MoveAndSlide();
                    ResolveContactDamage(step, ref damageCooldown, damageInterval);
                    stateTime -= step;
                    if (stateTime <= 0f)
                    {
                        state = AttackState.Recover;
                        stateTime = recoveryDuration;
                        Velocity = Vector2.Zero;
                        Modulate = new Color(0.82f, 0.47f, 0.24f);
                    }
                    break;

                case AttackState.Recover:
                    Velocity = Vector2.Zero;
                    stateTime -= step;
                    if (stateTime <= 0f)
                        state = AttackState.Approach;
                    break;
            }

            if (state != AttackState.Charge)
                ResolveContactDamage(step, ref damageCooldown, damageInterval);
        }
    }
}
