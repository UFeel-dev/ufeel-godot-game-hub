using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorScoreUpgradeEffect : SurvivorUpgradeEffect
    {
        [Export(PropertyHint.Range, "1,10000,1,or_greater")] private int points = 100;

        public override string? ValidationError()
        {
            return points > 0 ? null : "score bonus must be positive";
        }

        public override void Apply(SurvivorUpgradeContext context)
        {
            context.Score.AddBonus(points);
        }
    }
}
