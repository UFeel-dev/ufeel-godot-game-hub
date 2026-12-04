using System;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorStageDefinition : Resource
    {
        [Export] public string Id { get; set; } = string.Empty;

        [Export] public string DisplayName { get; set; } = string.Empty;

        [Export] public string FrenchDisplayName { get; set; } = string.Empty;

        [Export] public string RequiredStage { get; set; } = string.Empty;

        [Export] public SurvivorArenaTheme? Theme { get; set; }

        [Export] public string Music { get; set; } = "Survivor";

        [Export(PropertyHint.Range, "10,3600,1,or_greater")]
        public float DurationSeconds { get; set; } = 600f;

        [Export(PropertyHint.Range, "0,60,0.1")]
        public float FirstSpawnSeconds { get; set; } = 0.7f;

        [Export(PropertyHint.Range, "0.1,20,0.05,or_greater")]
        public float HealthMultiplier { get; set; } = 1f;

        [Export(PropertyHint.Range, "0.1,20,0.05,or_greater")]
        public float DamageMultiplier { get; set; } = 1f;

        [Export(PropertyHint.Range, "0,2,0.005")]
        public float HealthPerMinute { get; set; }

        [Export(PropertyHint.Range, "0,1,0.001")]
        public float HealthPerMinuteSquared { get; set; }

        [Export(PropertyHint.Range, "0,1,0.005")]
        public float DamagePerMinute { get; set; }

        [Export(PropertyHint.Range, "0,0.2,0.001")]
        public float SpeedPerMinute { get; set; }

        [Export(PropertyHint.Range, "0,2,0.01")]
        public float MaxSpeedBonus { get; set; }

        [Export] public Godot.Collections.Array<SurvivorWaveSegment> Segments { get; private set; } = new();

        [Export] public Godot.Collections.Array<SurvivorScriptedSpawn> ScriptedSpawns { get; private set; } = new();

        [Export] public SurvivorEnemyDefinition? Boss { get; set; }

        [Export(PropertyHint.Range, "0,3600,1,or_greater")]
        public float BossSeconds { get; set; }

        [Export] public bool Endless { get; set; }

        [Export] public Godot.Collections.Array<SurvivorEnemyDefinition> BossCycle { get; private set; } = new();

        [Export(PropertyHint.Range, "0,3600,1,or_greater")]
        public float BossInterval { get; set; } = 300f;

        [Export(PropertyHint.Range, "0,2,0.01")]
        public float EndlessHealthPerMinute { get; set; }

        public string DisplayNameFor(SpeechLanguage language)
        {
            return language == SpeechLanguage.French && !string.IsNullOrWhiteSpace(FrenchDisplayName) ? FrenchDisplayName : DisplayName;
        }

        public SurvivorEnemyScaling ScalingAt(float seconds)
        {
            float minutes = Mathf.Max(0f, seconds) / 60f;
            float health = HealthMultiplier * (1f + (HealthPerMinute * minutes) + (HealthPerMinuteSquared * minutes * minutes));
            if (Endless)
                health *= 1f + (EndlessHealthPerMinute * Mathf.Max(0f, minutes - (DurationSeconds / 60f)));

            float damage = DamageMultiplier * (1f + (DamagePerMinute * minutes));
            float speed = 1f + Mathf.Min(MaxSpeedBonus, SpeedPerMinute * minutes);
            return new SurvivorEnemyScaling(health, damage, speed);
        }

        public SurvivorEnemyScaling BossScalingAt(float seconds)
        {
            float minutes = Mathf.Max(0f, seconds) / 60f;
            float endless = Endless ? 1f + (EndlessHealthPerMinute * Mathf.Max(0f, minutes - (DurationSeconds / 60f))) : 1f;
            return new SurvivorEnemyScaling(HealthMultiplier * endless, DamageMultiplier, 1f);
        }

        public SurvivorEnemyDefinition? BossAt(int index)
        {
            if (!Endless)
                return index == 0 ? Boss : null;

            return BossCycle.Count == 0 ? null : BossCycle[index % BossCycle.Count];
        }

        public float BossTime(int index) => BossSeconds + (Endless ? index * BossInterval : 0f);

        public SurvivorWaveSegment? SegmentAt(float seconds)
        {
            SurvivorWaveSegment? last = null;
            foreach (SurvivorWaveSegment segment in Segments)
            {
                if (segment.Contains(seconds))
                    return segment;

                if (segment.StartSeconds <= seconds && (last == null || segment.EndSeconds > last.EndSeconds))
                    last = segment;
            }

            return last;
        }

        public string? ValidationError()
        {
            if (!SurvivorValidation.IsValidId(Id) || string.IsNullOrWhiteSpace(DisplayName))
                return "a stage needs a valid id and a display name";

            if (!SurvivorValidation.IsPositive(DurationSeconds) || !SurvivorValidation.IsNonNegative(FirstSpawnSeconds) ||
                !SurvivorValidation.IsPositive(HealthMultiplier) || !SurvivorValidation.IsPositive(DamageMultiplier) ||
                !SurvivorValidation.IsNonNegative(HealthPerMinute) || !SurvivorValidation.IsNonNegative(HealthPerMinuteSquared) ||
                !SurvivorValidation.IsNonNegative(DamagePerMinute) || !SurvivorValidation.IsNonNegative(SpeedPerMinute) ||
                !SurvivorValidation.IsNonNegative(MaxSpeedBonus) || !SurvivorValidation.IsNonNegative(BossSeconds))
            {
                return "a stage needs a positive duration, positive multipliers and non-negative growth";
            }

            if (Segments.Count == 0)
                return "a stage needs at least one wave segment";

            foreach (SurvivorWaveSegment? segment in Segments)
            {
                string? error = segment == null ? "a stage lists an empty wave segment" : segment.ValidationError();
                if (error != null)
                    return error;
            }

            foreach (SurvivorScriptedSpawn? spawn in ScriptedSpawns)
            {
                string? error = spawn == null ? "a stage lists an empty scripted spawn" : spawn.ValidationError();
                if (error != null)
                    return error;
            }

            if (Endless && (BossCycle.Count == 0 || !SurvivorValidation.IsPositive(BossInterval)))
                return "an endless stage needs a boss cycle and a positive boss interval";

            foreach (SurvivorEnemyDefinition? boss in BossCycle)
            {
                string? error = boss == null ? "a stage lists an empty boss" : boss.ValidationError();
                if (error != null)
                    return error;
            }

            return Boss?.ValidationError();
        }
    }
}
