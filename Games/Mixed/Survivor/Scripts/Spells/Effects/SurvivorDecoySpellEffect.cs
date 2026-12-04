using Godot;

namespace GameHub.Survivor
{
    /// <summary>Leaves a decoy where the caster stands. Enemies within its attraction radius chase and hit it instead.</summary>
    [GlobalClass]
    public partial class SurvivorDecoySpellEffect : SurvivorSpellEffect
    {
        [Export] private PackedScene? decoyScene;
        [Export(PropertyHint.Range, "0.1,30,0.1,or_greater")] private float duration = 5f;
        [Export(PropertyHint.Range, "1,100,1,or_greater")] private int health = 5;
        [Export(PropertyHint.Range, "1,2000,1,or_greater")] private float attractRadius = 450f;
        [Export] private SurvivorStrikeSpellEffect? explosion;

        public override bool DealsDamage => explosion?.DealsDamage == true;

        public override string? ValidationError()
        {
            if (decoyScene == null)
                return "decoy effect needs a decoy scene";

            if (!SurvivorValidation.IsPositive(duration) || health <= 0 || !SurvivorValidation.IsPositive(attractRadius))
                return "decoy effect needs a positive duration, health, and attraction radius";

            return explosion?.ValidationError();
        }

        public override bool Cast(SurvivorSpellContext context)
        {
            SurvivorDecoy? decoy = SurvivorSpellContext.Instantiate<SurvivorDecoy>(decoyScene!);
            if (decoy == null)
                return false;

            decoy.Initialize(context, duration, health, attractRadius, explosion);
            context.SpawnRunEntity(decoy, context.Caster.GlobalPosition);
            return true;
        }
    }
}
