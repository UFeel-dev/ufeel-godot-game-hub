using System;
using System.Collections.Generic;
using System.Linq;
using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorGameManager
    {
        private const Key DebugKey = Key.F9;
        private const string DebugArgument = "--survivor-debug";
        private const int DebugSpawnCount = 10;
        private const float VictoryTestLead = 10f;
        private const int LethalDamage = 100000;

        private static readonly float[] DebugSpeeds = { 1f, 2f, 4f, 0.5f };

        private bool debugGodMode;
        private float debugSpeed = 1f;
        private int debugSelection;
        private string debugStatus = string.Empty;

        private static bool IsDebugAvailable => OS.IsDebugBuild() || OS.GetCmdlineUserArgs().Contains(DebugArgument);

        private bool TryOpenDebugMenu()
        {
            if (!IsDebugAvailable || !UiFocus.IsFree || !FrameInput.KeyDown(DebugKey))
                return false;

            state = SurvivorGameState.Paused;
            hud!.SetTarget(null);
            debugStatus = string.Empty;
            OpenDebugMenu();
            return true;
        }

        private void OpenDebugMenu()
        {
            List<(string Label, Func<string?> Run)> actions = DebugActions();
            string[] labels = actions.Select(action => action.Label).ToArray();
            OpenScreen(new SurvivorMenu(UiKit.Shared, this, "Debug", labels, 0, debugStatus, debugSelection), selection =>
            {
                debugSelection = selection;
                string? status = actions[selection].Run();
                if (status == null)
                    return;

                debugStatus = status;
                OpenDebugMenu();
            });
        }

        private List<(string Label, Func<string?> Run)> DebugActions()
        {
            List<(string Label, Func<string?> Run)> actions = new()
            {
                ("Resume", () => ResumeFromDebug(() => { })),
                ($"God mode: {(debugGodMode ? "ON" : "OFF")}", () => (debugGodMode = !debugGodMode) ? "God mode on" : "God mode off"),
                ($"Game speed: x{debugSpeed}", CycleDebugSpeed),
                ($"Enemy spawns: {(spawnDirector.SpawningEnabled ? "ON" : "OFF")}", () => (spawnDirector.SpawningEnabled = !spawnDirector.SpawningEnabled) ? "Spawns on" : "Spawns off"),
                ("Level up", () => ResumeFromDebug(() => CollectExperience(progression.ExperienceToNextLevel - progression.Experience))),
                ("Unlock all spells", () => Run(spellController.UnlockAllSpells, "All spells unlocked")),
                ("Max spell levels", () => Run(spellController.MaximizeSpellLevels, "Unlocked spells at max level")),
                ("Reset cooldowns", () => Run(spellController.ResetCooldowns, "Cooldowns reset")),
                ("Max all stats", () => Run(Stats.Maximize, "Stats at their caps")),
                ("Heal to full", () => Run(() => playerHealth.Heal(playerHealth.MaxHealth), "Healed")),
                ("Kill all enemies", () => ResumeFromDebug(KillAllEnemies)),
            };

            foreach (SurvivorEnemyDefinition enemy in spawnDirector.EnemyTypes)
            {
                string name = enemy.Scene?.ResourcePath.GetFile().GetBaseName() ?? "enemy";
                actions.Add(($"Spawn {DebugSpawnCount} {name}", () => ResumeFromDebug(() => spawnDirector.SpawnNow(enemy, DebugSpawnCount))));
            }

            actions.AddRange(new (string, Func<string?>)[]
            {
                ("Next wave", () => ResumeFromDebug(SkipToNextWave)),
                ("Event: magnet", () => ResumeFromDebug(() => TriggerWaveEvent(SurvivorWaveEvent.Magnet))),
                ("Event: treasure", () => ResumeFromDebug(() => TriggerWaveEvent(SurvivorWaveEvent.Treasure))),
                ("Event: double XP", () => ResumeFromDebug(() => TriggerWaveEvent(SurvivorWaveEvent.DoubleExperience))),
                ("Drop heart, magnet and bomb", () => ResumeFromDebug(DropAllPickups)),
                ("Combo +10", () => ResumeFromDebug(AddDebugCombo)),
                ($"Jump to {SurvivorLocalization.Time((int)(SurvivorWaves.VictorySeconds - VictoryTestLead))}", () => ResumeFromDebug(() => score.Skip(Math.Max(0.1f, SurvivorWaves.VictorySeconds - VictoryTestLead - score.SurvivalTime)))),
                ("Win now", () => EndFromDebug(victory: true)),
                ("Lose now", () => EndFromDebug(victory: false)),
                ("Reset best records", () => Run(SurvivorRecords.Reset, "Records reset")),
            });
            return actions;
        }

        private static string Run(Action action, string status)
        {
            action();
            return status;
        }

        private string? ResumeFromDebug(Action action)
        {
            CloseScreen();
            state = SurvivorGameState.Playing;
            action();
            return null;
        }

        private string? EndFromDebug(bool victory)
        {
            CloseScreen();
            state = SurvivorGameState.Playing;
            EndRun(victory);
            return null;
        }

        private string CycleDebugSpeed()
        {
            int next = (Array.IndexOf(DebugSpeeds, debugSpeed) + 1) % DebugSpeeds.Length;
            debugSpeed = DebugSpeeds[next];
            return $"Game speed x{debugSpeed}";
        }

        private void KillAllEnemies()
        {
            foreach (Node node in GetTree().GetNodesInGroup(EnemyGroup))
            {
                if (node is SurvivorEnemyBase enemy && enemy.IsAlive)
                    enemy.TakeDamage(LethalDamage);
            }
        }

        private void SkipToNextWave()
        {
            float next = (SurvivorWaves.Number(score.SurvivalTime) * SurvivorWaves.CycleSeconds) + 0.01f;
            score.Skip(next - score.SurvivalTime);
        }

        private void DropAllPickups()
        {
            Vector2 center = player!.GlobalPosition;
            SurvivorPickup.Spawn(GetParent(), center + new Vector2(-120f, -90f), SurvivorPickupKind.Heart);
            SurvivorPickup.Spawn(GetParent(), center + new Vector2(0f, -150f), SurvivorPickupKind.Magnet);
            SurvivorPickup.Spawn(GetParent(), center + new Vector2(120f, -90f), SurvivorPickupKind.Bomb);
        }

        private void AddDebugCombo()
        {
            for (int i = 0; i < 10; i++)
                AddComboKill();
        }
    }
}
