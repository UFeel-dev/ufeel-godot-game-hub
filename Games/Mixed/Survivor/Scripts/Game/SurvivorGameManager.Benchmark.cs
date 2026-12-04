using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorGameManager
    {
        private const float BenchmarkBossSeconds = 2f;
        private const string BenchmarkArgument = "--survivor-benchmark";
        private const int BenchmarkEnemies = 400;
        private const int BenchmarkSpawnsPerFrame = 20;
        private const float BenchmarkReportInterval = 5f;
        private const float DefaultBenchmarkSeconds = 60f;

        private readonly List<double> benchmarkFrames = new();
        private float benchmarkDuration;
        private float benchmarkElapsed;
        private float benchmarkReportTimer;
        private ulong benchmarkLastTicks;
        private double benchmarkWorstPhysics;
        private double benchmarkWorstProcess;
        private int benchmarkBossPhase = -1;
        private SurvivorPerfOverlay? perfOverlay;
        private SurvivorVoiceDebugOverlay? voiceOverlay;

        private static float? BenchmarkSeconds()
        {
            foreach (string argument in OS.GetCmdlineUserArgs())
            {
                if (argument == BenchmarkArgument)
                    return DefaultBenchmarkSeconds;

                if (argument.StartsWith(BenchmarkArgument + "=", StringComparison.Ordinal) &&
                    float.TryParse(argument[(BenchmarkArgument.Length + 1)..], NumberStyles.Float, CultureInfo.InvariantCulture, out float seconds) &&
                    seconds > 0f)
                {
                    return seconds;
                }
            }

            return null;
        }

        private bool IsBenchmark => benchmarkDuration > 0f;

        private async void StartBenchmark(float seconds)
        {
            benchmarkDuration = seconds;
            benchmarkReportTimer = BenchmarkReportInterval;
            benchmarkLastTicks = Time.GetTicksUsec();
            perfOverlay!.Visible = true;
            BeginRunState();
            debugGodMode = true;
            await spellController.BeginRunAsync(listen: false);
            spellController.UnlockAllSpells();
            spellController.MaximizeSpellLevels();
            spellController.UnlockAllEvolutions();
            spellController.AutoCast = true;
            spawnDirector.EnemyLimitOverride = BenchmarkEnemies;
            GD.Print(FormattableString.Invariant($"Survivor benchmark: {seconds:0} s, {BenchmarkEnemies} enemies, all spells at max level"));
        }

        private void TickBenchmark()
        {
            ulong now = Time.GetTicksUsec();
            double frameMilliseconds = (now - benchmarkLastTicks) / 1000.0;
            benchmarkLastTicks = now;
            if (state == SurvivorGameState.UpgradeSelection && currentUpgradeChoices.Count > 0)
                CompleteUpgrade(0);

            if (!IsPlaying)
                return;

            benchmarkFrames.Add(frameMilliseconds);
            benchmarkWorstPhysics = Math.Max(benchmarkWorstPhysics, Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0);
            benchmarkWorstProcess = Math.Max(benchmarkWorstProcess, Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0);
            float unscaledDelta = (float)(frameMilliseconds / 1000.0);
            benchmarkElapsed += unscaledDelta;
            benchmarkReportTimer -= unscaledDelta;

            if (bossIndex == 0 && stage.BossAt(0) is SurvivorEnemyDefinition benchmarkBoss && benchmarkElapsed >= BenchmarkBossSeconds)
            {
                bossWarned = true;
                bossIndex = 1;
                boss = spawnDirector.SpawnBoss(benchmarkBoss) as SurvivorBossBase;
                GD.Print(FormattableString.Invariant($"Survivor benchmark: boss {boss?.Definition?.DisplayName ?? "missing"} with {boss?.MaxHealth ?? 0} health"));
            }

            if (boss != null && IsBossFight && benchmarkReportTimer <= 0f)
                boss.TakeDamage(Math.Max(1, boss.MaxHealth / 4));

            if (boss != null && benchmarkBossPhase != (IsBossFight ? boss.Phase : -1))
            {
                benchmarkBossPhase = IsBossFight ? boss.Phase : -1;
                GD.Print(FormattableString.Invariant($"Survivor benchmark: boss {(IsBossFight ? $"phase {boss.Phase + 1}" : "defeated")} at {benchmarkElapsed:0.0} s"));
            }

            int missing = BenchmarkEnemies - (SurvivorEnemyRegistry.Current?.Count ?? 0);
            if (missing > 0)
                spawnDirector.SpawnMixed(Math.Min(missing, BenchmarkSpawnsPerFrame));

            if (benchmarkReportTimer <= 0f)
            {
                benchmarkReportTimer = BenchmarkReportInterval;
                ReportBenchmark();
            }

            if (benchmarkElapsed >= benchmarkDuration)
            {
                foreach ((string spellId, SurvivorSpellStats.Entry spell) in SpellStats.ByDamage)
                    GD.Print(FormattableString.Invariant($"  {spellId}: {spell.Damage} damage, {spell.Kills} kills, {spell.Casts} casts"));

                GD.Print("Survivor benchmark done");
                GetTree().Quit();
            }
        }

        private void ReportBenchmark()
        {
            if (benchmarkFrames.Count == 0)
                return;

            List<double> sorted = benchmarkFrames.OrderBy(value => value).ToList();
            double average = sorted.Average();
            double p99 = sorted[Math.Min(sorted.Count - 1, (int)(sorted.Count * 0.99))];
            double worst = sorted[^1];
            GD.Print(FormattableString.Invariant(
                $"[{benchmarkElapsed,5:0.0} s] enemies {SurvivorEnemyRegistry.Current?.Count ?? 0,3} | frame avg {average:0.00} ms p99 {p99:0.00} ms worst {worst:0.00} ms | worst process {benchmarkWorstProcess:0.00} ms physics {benchmarkWorstPhysics:0.00} ms | nodes {Performance.GetMonitor(Performance.Monitor.ObjectNodeCount):0}"));
            benchmarkFrames.Clear();
            benchmarkWorstPhysics = 0.0;
            benchmarkWorstProcess = 0.0;
        }
    }
}
