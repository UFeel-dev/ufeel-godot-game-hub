using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorTargetingStatus : SurvivorStatus
    {
        [Export] private SurvivorEnemyTarget target = SurvivorEnemyTarget.NearestEnemy;

        public override SurvivorEnemyTarget? TargetOverride => target;
    }
}
