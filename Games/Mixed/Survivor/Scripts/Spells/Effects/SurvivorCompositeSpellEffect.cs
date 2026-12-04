using System.Linq;
using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorCompositeSpellEffect : SurvivorSpellEffect
    {
        [Export] private Godot.Collections.Array<SurvivorSpellEffect> effects = new();

        public override bool DealsDamage => effects.Any(effect => effect?.DealsDamage == true);

        public override string? ValidationError()
        {
            if (effects.Count == 0)
                return "composite effect needs at least one effect";

            foreach (SurvivorSpellEffect? effect in effects)
            {
                string? error = effect == null ? "composite effect lists an empty effect" : effect.ValidationError();
                if (error != null)
                    return error;
            }

            return null;
        }

        public override bool Cast(SurvivorSpellContext context)
        {
            bool cast = false;
            foreach (SurvivorSpellEffect effect in effects)
                cast |= effect.Cast(context);

            return cast;
        }
    }
}
