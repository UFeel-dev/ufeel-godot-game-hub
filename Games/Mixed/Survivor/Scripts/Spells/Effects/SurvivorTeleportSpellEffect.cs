using System;
using Godot;

namespace GameHub.Survivor
{
    /// <summary>Teleports the caster toward the mouse or gaze point, or next to the nearest enemy when neither is available.</summary>
    [GlobalClass]
    public partial class SurvivorTeleportSpellEffect : SurvivorSpellEffect
    {
        [Export(PropertyHint.Range, "1,3000,1,or_greater")] private float maxDistance = 320f;
        [Export(PropertyHint.Range, "0,500,1,or_greater")] private float enemyStopDistance = 48f;
        [Export] private SurvivorStrikeSpellEffect? flash;

        public override bool DealsDamage => flash?.DealsDamage == true;

        public override string? ValidationError()
        {
            if (!SurvivorValidation.IsPositive(maxDistance) || !SurvivorValidation.IsNonNegative(enemyStopDistance))
                return "teleport effect needs a positive maximum distance and a non-negative enemy stop distance";

            return flash?.ValidationError();
        }

        public override bool Cast(SurvivorSpellContext context)
        {
            SurvivorPlayerController caster = context.Caster;
            if (caster.IsMovementOverridden)
                return false;

            Vector2? destination = FindDestination(context);
            if (destination == null)
                return false;

            flash?.Spawn(context, caster.GlobalPosition, caster.LookDirection, 0f);
            caster.Teleport(destination.Value);
            flash?.Spawn(context, caster.GlobalPosition, caster.LookDirection, 0f);
            return true;
        }

        private Vector2? FindDestination(SurvivorSpellContext context)
        {
            Vector2 origin = context.Caster.GlobalPosition;
            float reach = maxDistance * context.EffectMultiplier;
            if (context.Caster.AimPoint is Vector2 aimPoint)
                return origin + (aimPoint - origin).LimitLength(reach);

            SurvivorEnemyBase? enemy = context.FindNearestEnemy(reach + enemyStopDistance);
            if (enemy == null)
                return null;

            Vector2 toEnemy = enemy.GlobalPosition - origin;
            return origin + toEnemy.LimitLength(Math.Max(0f, toEnemy.Length() - enemyStopDistance));
        }
    }
}
