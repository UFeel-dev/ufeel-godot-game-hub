using Godot;

namespace GameHub.Survivor
{
    /// <summary>Moves the caster forward. The trail and the landing strike are optional.</summary>
    [GlobalClass]
    public partial class SurvivorDashSpellEffect : SurvivorSpellEffect
    {
        [Export(PropertyHint.Range, "1,2000,1,or_greater")] private float distance = 220f;
        [Export(PropertyHint.Range, "0.05,3,0.01,or_greater")] private float duration = 0.18f;
        [Export] private bool invulnerable = true;
        [Export] private SurvivorZoneSpellEffect? trail;
        [Export(PropertyHint.Range, "1,500,1,or_greater")] private float trailSpacing = 40f;
        [Export] private SurvivorStrikeSpellEffect? landingStrike;

        public override string? ValidationError()
        {
            if (!float.IsFinite(distance) || distance <= 0f ||
                !float.IsFinite(duration) || duration <= 0f ||
                !float.IsFinite(trailSpacing) || trailSpacing <= 0f)
            {
                return "dash effect needs a positive distance, duration, and trail spacing";
            }

            return trail?.ValidationError() ?? landingStrike?.ValidationError();
        }

        public override bool Cast(SurvivorSpellContext context)
        {
            Vector2 displacement = context.Caster.LookDirection * distance;
            if (!SurvivorDashMotion.TryStart(context, displacement, duration, trail, trailSpacing, landingStrike))
                return false;

            if (invulnerable)
                context.Caster.Buffs.GrantInvulnerability(duration);

            return true;
        }
    }
}
