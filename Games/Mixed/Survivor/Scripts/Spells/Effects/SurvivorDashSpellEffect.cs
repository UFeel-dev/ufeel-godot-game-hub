using Godot;

namespace GameHub.Survivor
{
    /// <summary>
    /// Moves the caster forward. The trail is optional. The optional landing strike is telegraphed at the landing
    /// point during the dash and strikes when the caster arrives.
    /// </summary>
    [GlobalClass]
    public partial class SurvivorDashSpellEffect : SurvivorSpellEffect
    {
        private const float ArenaMargin = 64f;

        [Export(PropertyHint.Range, "1,2000,1,or_greater")] private float distance = 220f;
        [Export(PropertyHint.Range, "0.05,3,0.01,or_greater")] private float duration = 0.18f;
        [Export] private bool invulnerable = true;
        [Export] private Color afterimageColor = new(0.4f, 0.95f, 0.8f, 0.6f);
        [Export] private SurvivorZoneSpellEffect? trail;
        [Export(PropertyHint.Range, "1,500,1,or_greater")] private float trailSpacing = 40f;
        [Export] private SurvivorStrikeSpellEffect? landingStrike;

        public override bool DealsDamage => trail?.DealsDamage == true || landingStrike?.DealsDamage == true;

        public override string? ValidationError()
        {
            if (!SurvivorValidation.IsPositive(distance) ||
                !SurvivorValidation.IsPositive(duration) ||
                !SurvivorValidation.IsPositive(trailSpacing))
            {
                return "dash effect needs a positive distance, duration, and trail spacing";
            }

            return trail?.ValidationError() ?? landingStrike?.ValidationError();
        }

        public override bool Cast(SurvivorSpellContext context)
        {
            SurvivorPlayerController caster = context.Caster;
            Vector2 displacement = caster.LookDirection * distance * context.EffectMultiplier;
            if (!SurvivorDashMotion.TryStart(context, displacement, duration, afterimageColor, trail, trailSpacing))
                return false;

            if (invulnerable)
                caster.Buffs.GrantInvulnerability(duration);

            Vector2 landing = SurvivorArena.ClampInside(caster.GlobalPosition + displacement, ArenaMargin);
            landingStrike?.Spawn(context, landing, caster.LookDirection, duration);
            return true;
        }
    }
}
