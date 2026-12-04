using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorRepeatSpellEffect : SurvivorSpellEffect
    {
        [Export] private SurvivorSpellEffect? effect;
        [Export(PropertyHint.Range, "1,30,1")] private int count = 3;
        [Export(PropertyHint.Range, "0.01,5,0.01")] private float interval = 0.2f;

        public override bool DealsDamage => effect?.DealsDamage == true;

        public override string? ValidationError()
        {
            if (effect == null || count < 1 || !SurvivorValidation.IsPositive(interval))
                return "repeat effect needs an effect, a positive count and a positive interval";

            return effect.ValidationError();
        }

        public override bool Cast(SurvivorSpellContext context)
        {
            if (!effect!.Cast(context))
                return false;

            for (int i = 1; i < count; i++)
            {
                context.Tree.CreateTimer(i * interval, false).Timeout += () =>
                {
                    if (context.CanCast)
                        effect.Cast(context);
                };
            }

            return true;
        }
    }
}
