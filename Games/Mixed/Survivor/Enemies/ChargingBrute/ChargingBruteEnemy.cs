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

        private AttackState state;
        private Vector2 chargeDirection = Vector2.Right;
        private float stateTime;

        protected override bool ValidateArchetypeConfiguration()
        {
            return float.IsFinite(approachSpeed) && approachSpeed > 0f &&
                   float.IsFinite(chargeTriggerDistance) && chargeTriggerDistance > 0f &&
                   float.IsFinite(telegraphDuration) && telegraphDuration > 0f &&
                   float.IsFinite(chargeSpeed) && chargeSpeed > approachSpeed &&
                   float.IsFinite(chargeDuration) && chargeDuration > 0f &&
                   float.IsFinite(recoveryDuration) && recoveryDuration > 0f;
        }

        protected override Vector2 Steer(float deltaTime)
        {
            Vector2 toTarget = Target.GlobalPosition - GlobalPosition;
            switch (state)
            {
                case AttackState.Approach:
                    if (toTarget.LengthSquared() > chargeTriggerDistance * chargeTriggerDistance)
                        return toTarget.Normalized() * approachSpeed;

                    chargeDirection = toTarget.LengthSquared() > 0f ? toTarget.Normalized() : Vector2.Right;
                    state = AttackState.Telegraph;
                    stateTime = telegraphDuration;
                    Modulate = new Color(1f, 0.8f, 0.32f);
                    return Vector2.Zero;

                case AttackState.Telegraph:
                    stateTime -= deltaTime;
                    if (stateTime <= 0f)
                    {
                        state = AttackState.Charge;
                        stateTime = chargeDuration;
                        Modulate = new Color(1f, 0.36f, 0.18f);
                    }

                    return Vector2.Zero;

                case AttackState.Charge:
                    stateTime -= deltaTime;
                    if (stateTime > 0f)
                        return chargeDirection * chargeSpeed;

                    state = AttackState.Recover;
                    stateTime = recoveryDuration;
                    Modulate = new Color(0.82f, 0.47f, 0.24f);
                    return Vector2.Zero;

                default:
                    stateTime -= deltaTime;
                    if (stateTime <= 0f)
                        state = AttackState.Approach;

                    return Vector2.Zero;
            }
        }
    }
}
