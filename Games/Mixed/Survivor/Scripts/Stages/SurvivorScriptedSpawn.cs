using Godot;

namespace GameHub.Survivor
{
    public enum SurvivorSpawnPattern
    {
        Ring,
        Line,
        Cluster,
        Surround,
    }

    [GlobalClass]
    public partial class SurvivorScriptedSpawn : Resource
    {
        [Export(PropertyHint.Range, "0,3600,0.1,or_greater")]
        public float TimeSeconds { get; set; }

        [Export] public SurvivorEnemyDefinition? Enemy { get; set; }

        [Export(PropertyHint.Range, "1,200,1,or_greater")]
        public int Count { get; set; } = 12;

        [Export] public SurvivorSpawnPattern Pattern { get; set; } = SurvivorSpawnPattern.Ring;

        [Export(PropertyHint.Range, "100,2000,10,or_greater")]
        public float Distance { get; set; } = 560f;

        [Export] public bool Elite { get; set; }

        public string? ValidationError()
        {
            if (!SurvivorValidation.IsNonNegative(TimeSeconds) || Count <= 0 || !SurvivorValidation.IsPositive(Distance))
                return "a scripted spawn needs a non-negative time, a positive count and a positive distance";

            return Enemy == null ? "a scripted spawn needs an enemy" : Enemy.ValidationError();
        }
    }
}
