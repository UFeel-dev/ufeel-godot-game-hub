using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorEnemyDefinition : Resource
    {
        [Export] public PackedScene? Scene { get; set; }

        [Export(PropertyHint.Range, "0.01,100,0.01,or_greater")]
        public float SpawnWeight { get; set; } = 1f;

        [Export(PropertyHint.Range, "0,5000,1,or_greater")]
        public float MinimumSpawnDistance { get; set; } = 680f;

        [Export(PropertyHint.Range, "0,5000,1,or_greater")]
        public float MaximumSpawnDistance { get; set; } = 900f;

        [Export(PropertyHint.Range, "0,3600,1,or_greater")]
        public float MinimumSurvivalTime { get; set; }
    }
}
