using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorOrbitSpellEffect : SurvivorSpellEffect
    {
        [Export] private SurvivorHit? hit;
        [Export(PropertyHint.Range, "1,16,1")] private int blades = 4;
        [Export(PropertyHint.Range, "10,1000,1")] private float radius = 110f;
        [Export(PropertyHint.Range, "0.1,30,0.1")] private float angularSpeed = 5f;
        [Export(PropertyHint.Range, "0.1,30,0.1")] private float duration = 4f;
        [Export(PropertyHint.Range, "4,200,1")] private float bladeRadius = 22f;
        [Export(PropertyHint.Range, "0.05,5,0.05")] private float hitInterval = 0.4f;
        [Export] private Color color = new(0.85f, 0.95f, 1f);

        public override bool DealsDamage => hit?.DealsDamage == true;

        public override string? ValidationError()
        {
            if (hit == null || blades < 1 || !SurvivorValidation.IsPositive(radius) || !SurvivorValidation.IsPositive(angularSpeed) ||
                !SurvivorValidation.IsPositive(duration) || !SurvivorValidation.IsPositive(bladeRadius) || !SurvivorValidation.IsPositive(hitInterval))
            {
                return "orbit effect needs a hit and positive blades, radius, speed, duration, blade radius and hit interval";
            }

            return hit.ValidationError();
        }

        public override bool Cast(SurvivorSpellContext context)
        {
            SurvivorOrbit orbit = new();
            orbit.Initialize(context, hit!, blades, radius * context.AreaMultiplier, angularSpeed, duration * context.EffectMultiplier, bladeRadius * context.AreaMultiplier, hitInterval, color);
            context.SpawnRunEntity(orbit, context.Caster.GlobalPosition);
            return true;
        }
    }
}
