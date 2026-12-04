using Godot;

namespace GameHub.Survivor
{
    /// <summary>Spawns a lasting zone on the nearest enemy in auto-aim range, or in front of the caster when there is none.</summary>
    [GlobalClass]
    public partial class SurvivorZoneSpellEffect : SurvivorSpellEffect
    {
        [Export] private PackedScene? zoneScene;
        [Export(PropertyHint.Range, "0,3000,1,or_greater")] private float autoAimRange;
        [Export(PropertyHint.Range, "0,1000,1,or_greater")] private float castDistance;
        [Export(PropertyHint.Range, "0.1,60,0.1,or_greater")] private float duration = 4f;
        [Export(PropertyHint.Range, "0.05,10,0.05,or_greater")] private float tickInterval = 0.5f;
        [Export] private SurvivorHit? tickHit;
        [Export(PropertyHint.Range, "0,2000,1,or_greater")] private float pullSpeed;
        [Export] private SurvivorHit? expirationHit;
        [Export] private bool followCaster;
        [Export(PropertyHint.Range, "0,500,1,or_greater")] private float driftSpeed;

        public override bool DealsDamage => tickHit?.DealsDamage == true || expirationHit?.DealsDamage == true;

        public override string? ValidationError()
        {
            if (zoneScene == null)
                return "zone effect needs a zone scene";

            if (!SurvivorValidation.IsNonNegative(autoAimRange) ||
                !SurvivorValidation.IsNonNegative(castDistance) ||
                !SurvivorValidation.IsPositive(duration) ||
                !SurvivorValidation.IsPositive(tickInterval) ||
                !SurvivorValidation.IsNonNegative(pullSpeed) ||
                !SurvivorValidation.IsNonNegative(driftSpeed))
            {
                return "zone effect needs a non-negative auto-aim range, cast distance, pull speed, and drift speed, and a positive duration and tick interval";
            }

            return tickHit?.ValidationError() ?? expirationHit?.ValidationError();
        }

        public override bool Cast(SurvivorSpellContext context)
        {
            SurvivorEnemyBase? target = context.FindNearestEnemy(autoAimRange);
            SurvivorPlayerController caster = context.Caster;
            return Spawn(context, target?.GlobalPosition ?? caster.GlobalPosition + (caster.LookDirection * castDistance));
        }

        public bool Spawn(SurvivorSpellContext context, Vector2 globalPosition)
        {
            SurvivorZone? zone = SurvivorSpellContext.Instantiate<SurvivorZone>(zoneScene!);
            if (zone == null)
                return false;

            zone.Initialize(
                context,
                new SurvivorZoneSettings(duration, tickInterval, tickHit, pullSpeed, expirationHit, followCaster, driftSpeed));
            context.SpawnRunEntity(zone, globalPosition);
            return true;
        }
    }
}
