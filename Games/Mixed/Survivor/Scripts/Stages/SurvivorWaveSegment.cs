using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorWaveSegment : Resource
    {
        [Export(PropertyHint.Range, "0,3600,0.1,or_greater")]
        public float StartSeconds { get; set; }

        [Export(PropertyHint.Range, "0,3600,0.1,or_greater")]
        public float EndSeconds { get; set; } = 60f;

        [Export] public Godot.Collections.Array<SurvivorEnemyDefinition> Enemies { get; private set; } = new();

        [Export(PropertyHint.Range, "0.1,60,0.05,or_greater")]
        public float SpawnIntervalStart { get; set; } = 2f;

        [Export(PropertyHint.Range, "0.1,60,0.05,or_greater")]
        public float SpawnIntervalEnd { get; set; } = 2f;

        [Export(PropertyHint.Range, "1,50,0.01,or_greater")]
        public float GroupSizeStart { get; set; } = 1f;

        [Export(PropertyHint.Range, "1,50,0.01,or_greater")]
        public float GroupSizeEnd { get; set; } = 1f;

        [Export(PropertyHint.Range, "1,500,1,or_greater")]
        public int EnemyLimit { get; set; } = 40;

        [Export(PropertyHint.Range, "0,1,0.005")]
        public float EliteChance { get; set; }

        public bool Contains(float seconds) => seconds >= StartSeconds && seconds < EndSeconds;

        public float SpawnInterval(float seconds) => Mathf.Lerp(SpawnIntervalStart, SpawnIntervalEnd, Progress(seconds));

        public int GroupSize(float seconds) => Mathf.Max(1, Mathf.FloorToInt(Mathf.Lerp(GroupSizeStart, GroupSizeEnd, Progress(seconds))));

        public string? ValidationError()
        {
            if (!SurvivorValidation.IsNonNegative(StartSeconds) || !(EndSeconds > StartSeconds))
                return "a wave segment must end after it starts";

            if (!SurvivorValidation.IsPositive(SpawnIntervalStart) || !SurvivorValidation.IsPositive(SpawnIntervalEnd) ||
                GroupSizeStart < 1f || GroupSizeEnd < 1f || EnemyLimit <= 0 || EliteChance is < 0f or > 1f)
            {
                return "a wave segment needs positive spawn intervals, group sizes of at least 1 and a positive enemy limit";
            }

            if (Enemies.Count == 0)
                return "a wave segment needs at least one enemy";

            foreach (SurvivorEnemyDefinition? enemy in Enemies)
            {
                string? error = enemy == null ? "a wave segment lists an empty enemy" : enemy.ValidationError();
                if (error != null)
                    return error;
            }

            return null;
        }

        private float Progress(float seconds) => Mathf.Clamp((seconds - StartSeconds) / (EndSeconds - StartSeconds), 0f, 1f);
    }
}
