using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorCompositeUpgradeEffect : SurvivorUpgradeEffect
    {
        [Export]
        public Godot.Collections.Array<SurvivorUpgradeEffect> Effects { get; private set; } = new();

        public override bool CanApply(SurvivorUpgradeContext context)
        {
            if (Effects.Count == 0)
                return false;

            foreach (SurvivorUpgradeEffect? effect in Effects)
            {
                if (effect == null || !effect.CanApply(context))
                    return false;
            }

            return true;
        }

        public override string? ValidationError()
        {
            if (Effects.Count == 0)
                return "composite effect needs at least one child effect";

            foreach (SurvivorUpgradeEffect? effect in Effects)
            {
                if (effect == null)
                    return "composite effect contains an empty child effect";

                string? error = effect.ValidationError();
                if (error != null)
                    return error;
            }

            return null;
        }

        public override void Apply(SurvivorUpgradeContext context)
        {
            foreach (SurvivorUpgradeEffect effect in Effects)
                effect.Apply(context);
        }
    }
}
