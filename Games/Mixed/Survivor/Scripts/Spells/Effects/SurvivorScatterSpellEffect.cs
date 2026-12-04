using Godot;

namespace GameHub.Survivor
{
    /// <summary>Drops several strikes at random points around the caster, one after the other.</summary>
    [GlobalClass]
    public partial class SurvivorScatterSpellEffect : SurvivorSpellEffect
    {
        [Export] private SurvivorStrikeSpellEffect? strike;
        [Export(PropertyHint.Range, "1,50,1,or_greater")] private int count = 6;
        [Export(PropertyHint.Range, "1,2000,1,or_greater")] private float radius = 260f;
        [Export(PropertyHint.Range, "0,2,0.01,or_greater")] private float interval = 0.15f;

        public override bool DealsDamage => strike?.DealsDamage == true;

        public override string? ValidationError()
        {
            if (strike == null)
                return "scatter effect needs a strike";

            if (count <= 0 || !SurvivorValidation.IsPositive(radius) || !SurvivorValidation.IsNonNegative(interval))
                return "scatter effect needs a positive count and radius, and a non-negative interval";

            return strike.ValidationError();
        }

        public override bool Cast(SurvivorSpellContext context)
        {
            Vector2 center = context.Caster.GlobalPosition;
            for (int i = 0; i < count; i++)
            {
                Vector2 direction = Vector2.FromAngle(GD.Randf() * Mathf.Tau);
                float distance = radius * Mathf.Sqrt(GD.Randf());
                if (!strike!.Spawn(context, center + (direction * distance), direction, i * interval))
                    return false;
            }

            return true;
        }
    }
}
