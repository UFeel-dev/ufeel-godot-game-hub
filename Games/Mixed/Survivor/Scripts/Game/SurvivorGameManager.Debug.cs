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
        private const Key DebugKey = Key.F9;
        private const string DebugArgument = "--survivor-debug";
        private const float VictoryTestLead = 10f;
        private const float SkipSeconds = 30f;
        private const int LethalDamage = 100000;
        private const int ComboStep = 10;
        private const int PatternCount = 16;
        private const float PatternDistance = 520f;
        private const string ThemeFolder = "res://Games/Mixed/Survivor/Resources/Themes/";

        private static readonly float[] DebugSpeeds = { 0.25f, 0.5f, 1f, 2f, 4f };
        private static readonly int[] SpawnCounts = { 1, 5, 10, 25 };
        private static readonly int[] StressCounts = { 100, 300, 500 };
        private static readonly string[] ThemeNames = { "Grove", "Ember", "Crypt", "Rift" };

        private bool debugGodMode;
        private float debugSpeed = 1f;
        private int spawnCount = 10;
        private SurvivorSound debugSound;
        private SurvivorSpawnPattern debugPattern;
        private SurvivorEliteModifier debugElite;
        private int debugTheme;
        private int debugTab;
        private int debugRow;

        private static bool IsDebugAvailable => OS.IsDebugBuild() || OS.GetCmdlineUserArgs().Contains(DebugArgument);

        private static T Step<T>(T[] values, T current, int direction)
            where T : IEquatable<T>
        {
            int index = Math.Max(0, Array.FindIndex(values, value => value.Equals(current)));
            return values[Math.Clamp(index + direction, 0, values.Length - 1)];
        }

        private static string SpeedText(float speed)
        {
            return FormattableString.Invariant($"x{speed}");
        }

        private static float StatStep(SurvivorStat stat)
        {
            return stat switch
            {
                SurvivorStat.Piercing => 1f,
                SurvivorStat.Damage => 0.25f,
                SurvivorStat.CriticalChance or SurvivorStat.CooldownReduction => 0.05f,
                _ => 0.1f,
            };
        }

        private bool TryOpenDebugMenu()
        {
            if (!IsDebugAvailable || !UiFocus.IsFree || !FrameInput.KeyDown(DebugKey))
                return false;

            OpenDebugMenu();
            return true;
        }

        private void OpenDebugMenu()
        {
            state = SurvivorGameState.Paused;
            hud!.SetTarget(null);
            SurvivorDebugMenu menu = new(UiKit.Shared, this, DebugCategories(), debugTab, debugRow);
            OpenScreen(menu, _ =>
            {
                debugTab = menu.Tab;
                debugRow = menu.Row;
                Action? pending = menu.Pending;
                CloseScreen();
                state = SurvivorGameState.Playing;
                pending?.Invoke();
            });
        }

        private List<(string Name, IReadOnlyList<SurvivorDebugRow> Rows)> DebugCategories()
        {
            return new List<(string, IReadOnlyList<SurvivorDebugRow>)>
            {
                ("Run", RunRows()),
                ("Player", PlayerRows()),
                ("Spells", SpellRows()),
                ("Enemies", EnemyRows()),
                ("Events", EventRows()),
                ("Perf", PerfRows()),
                ("Voice", VoiceRows()),
                ("Audio", AudioRows()),
            };
        }

        private List<SurvivorDebugRow> RunRows()
        {
            return new List<SurvivorDebugRow>
            {
                SurvivorDebugRow.Resume("Resume", () => { }),
                SurvivorDebugRow.Toggle("God mode", () => debugGodMode, value => debugGodMode = value),
                SurvivorDebugRow.Choice("Game speed", () => SpeedText(debugSpeed), direction =>
                {
                    debugSpeed = Step(DebugSpeeds, debugSpeed, direction);
                    return $"Game speed {SpeedText(debugSpeed)}";
                }),
                SurvivorDebugRow.Command($"Skip {SkipSeconds:0} seconds", () => Skip(SkipSeconds), CurrentTime),
                SurvivorDebugRow.Command("Next wave", SkipToNextWave, () => $"Wave {SurvivorWaves.Number(score.SurvivalTime)}"),
                SurvivorDebugRow.Command(
                    $"Jump to {SurvivorLocalization.Time((int)(stage.DurationSeconds - VictoryTestLead))}",
                    () => Skip(stage.DurationSeconds - VictoryTestLead - score.SurvivalTime),
                    isEnabled: () => score.SurvivalTime < stage.DurationSeconds - VictoryTestLead),
                SurvivorDebugRow.Command(
                    "Jump to boss warning",
                    () => Skip(stage.BossTime(bossIndex) - BossWarningSeconds - 2f - score.SurvivalTime),
                    isEnabled: () => stage.BossAt(bossIndex) != null && !IsBossFight && score.SurvivalTime < stage.BossTime(bossIndex) - BossWarningSeconds - 2f),
                SurvivorDebugRow.Choice("Stage", () => stage.DisplayName, direction =>
                {
                    int count = stageCatalog.Stages.Count;
                    int index = (stageCatalog.Stages.IndexOf(stage) + direction + count) % count;
                    SelectStage(stageCatalog.Stages[index]);
                    return $"Stage {stage.DisplayName}";
                }),
                SurvivorDebugRow.Resume("Win now", () => EndRun(victory: true)),
                SurvivorDebugRow.Resume("Lose now", () => EndRun(victory: false)),
                SurvivorDebugRow.Choice("Arena theme", () => ThemeNames[debugTheme], direction =>
                {
                    debugTheme = (debugTheme + direction + ThemeNames.Length) % ThemeNames.Length;
                    if (SurvivorArena.Current != null)
                        SurvivorArena.Current.Theme = GD.Load<SurvivorArenaTheme>($"{ThemeFolder}{ThemeNames[debugTheme]}.tres");

                    return $"Arena theme {ThemeNames[debugTheme]}";
                }),
                SurvivorDebugRow.Command("Grant 100 essence", () =>
                {
                    SurvivorMetaProgress.AddEssence(100);
                    return $"Essence {SurvivorMetaProgress.Essence}";
                }),
                SurvivorDebugRow.Command("Clear all stages", () =>
                {
                    foreach (SurvivorStageDefinition cleared in stageCatalog.Stages)
                        SurvivorMetaProgress.MarkCleared(cleared.Id);

                    return "Every stage unlocked";
                }),
                SurvivorDebugRow.Command("Reset meta progress", () =>
                {
                    SurvivorMetaProgress.Reset();
                    return "Essence, upgrades and cleared stages reset";
                }),
                SurvivorDebugRow.Command("Reset best records", ResetRecords, () => $"{SurvivorRecords.BestScore} - {SurvivorLocalization.Time(SurvivorRecords.BestSeconds)}"),
            };
        }

        private List<SurvivorDebugRow> PlayerRows()
        {
            List<SurvivorDebugRow> rows = new()
            {
                SurvivorDebugRow.Resume("Level up", () => CollectExperience(progression.ExperienceToNextLevel - progression.Experience)),
                SurvivorDebugRow.Command("Heal to full", HealFully, () => $"{playerHealth.CurrentHealth} / {playerHealth.MaxHealth}"),
                SurvivorDebugRow.Command("Max all stats", () =>
                {
                    Stats.Maximize();
                    return "Stats at their caps";
                }),
                SurvivorDebugRow.Command("Reset stats", () =>
                {
                    Stats.Reset();
                    return "Stats reset";
                }),
                SurvivorDebugRow.Command($"Combo +{ComboStep}", AddDebugCombo, () => combo.Count.ToString(CultureInfo.InvariantCulture)),
            };

            foreach (SurvivorStat stat in SurvivorRunStats.Stats)
            {
                rows.Add(SurvivorDebugRow.Choice(
                    $"Stat {SurvivorLocalization.StatLabel(stat)}",
                    () => SurvivorLocalization.StatValue(stat, Stats.Bonus(stat)),
                    direction =>
                    {
                        Stats.Add(stat, direction * StatStep(stat));
                        return $"{SurvivorLocalization.StatLabel(stat)} {SurvivorLocalization.StatValue(stat, Stats.Bonus(stat))}";
                    }));
            }

            return rows;
        }

        private List<SurvivorDebugRow> SpellRows()
        {
            List<SurvivorDebugRow> rows = new()
            {
                SurvivorDebugRow.Command("Unlock all spells", () =>
                {
                    spellController.UnlockAllSpells();
                    return "All spells unlocked";
                }),
                SurvivorDebugRow.Command("Max spell levels", () =>
                {
                    spellController.MaximizeSpellLevels();
                    return "Unlocked spells at max level";
                }),
                SurvivorDebugRow.Command("Unlock all evolutions", () =>
                {
                    spellController.UnlockAllEvolutions();
                    return "Evolutions unlocked";
                }),
                SurvivorDebugRow.Command("Reset cooldowns", () =>
                {
                    spellController.ResetCooldowns();
                    return "Cooldowns reset";
                }),
            };

            foreach (SurvivorSpellDefinition spell in spellController.SpellDefinitions)
            {
                rows.Add(SurvivorDebugRow.Choice(
                    spell.DisplayName,
                    () => SpellLevelText(spell.Id),
                    direction => RaiseSpell(spell, direction),
                    () => spellController.CanUnlockSpell(spell.Id) || spellController.CanLevelUpSpell(spell.Id)));
            }

            return rows;
        }

        private List<SurvivorDebugRow> EnemyRows()
        {
            List<SurvivorDebugRow> rows = new()
            {
                SurvivorDebugRow.Toggle("Enemy spawns", () => spawnDirector.SpawningEnabled, value => spawnDirector.SpawningEnabled = value),
                SurvivorDebugRow.Resume("Kill all enemies", KillAllEnemies),
                SurvivorDebugRow.Choice("Spawn count", () => spawnCount.ToString(CultureInfo.InvariantCulture), direction =>
                {
                    spawnCount = Step(SpawnCounts, spawnCount, direction);
                    return $"Spawns {spawnCount} at a time";
                }),
            };

            foreach (SurvivorEnemyDefinition enemy in spawnDirector.EnemyTypes)
            {
                string name = enemy.DisplayName;
                rows.Add(SurvivorDebugRow.Command($"Spawn {name}", () =>
                {
                    spawnDirector.SpawnNow(enemy, spawnCount);
                    return $"Spawned {spawnCount} {name}";
                }));
            }

            rows.Add(SurvivorDebugRow.Choice("Spawn elite", () => debugElite.ToString(), direction =>
            {
                int count = Enum.GetValues<SurvivorEliteModifier>().Length;
                debugElite = (SurvivorEliteModifier)(((int)debugElite + direction + count) % count);
                SurvivorEnemyDefinition enemy = spawnDirector.EnemyTypes[(int)debugElite % spawnDirector.EnemyTypes.Count];
                spawnDirector.SpawnElite(enemy, debugElite);
                return $"Spawned a {debugElite} {enemy.DisplayName}";
            }));
            rows.Add(SurvivorDebugRow.Choice("Spawn pattern", () => debugPattern.ToString(), direction =>
            {
                int count = Enum.GetValues<SurvivorSpawnPattern>().Length;
                debugPattern = (SurvivorSpawnPattern)(((int)debugPattern + direction + count) % count);
                spawnDirector.SpawnPattern(spawnDirector.EnemyTypes[0], PatternCount, debugPattern, PatternDistance);
                return $"Spawned a {debugPattern} of {PatternCount}";
            }));
            rows.Add(SurvivorDebugRow.Command("Stage scaling", () =>
            {
                SurvivorEnemyScaling scaling = stage.ScalingAt(score.SurvivalTime);
                return FormattableString.Invariant($"Health x{scaling.Health:0.00} damage x{scaling.Damage:0.00} speed x{scaling.Speed:0.00}");
            }));

            return rows;
        }

        private List<SurvivorDebugRow> EventRows()
        {
            return new List<SurvivorDebugRow>
            {
                SurvivorDebugRow.Resume("Event magnet", () => TriggerWaveEvent(SurvivorWaveEvent.Magnet)),
                SurvivorDebugRow.Resume("Event treasure", () => TriggerWaveEvent(SurvivorWaveEvent.Treasure)),
                SurvivorDebugRow.Resume("Event double XP", () => TriggerWaveEvent(SurvivorWaveEvent.DoubleExperience)),
                SurvivorDebugRow.Command("Drop heart", () => Drop(SurvivorPickupKind.Heart, new Vector2(-120f, -90f))),
                SurvivorDebugRow.Command("Drop magnet", () => Drop(SurvivorPickupKind.Magnet, new Vector2(0f, -150f))),
                SurvivorDebugRow.Command("Drop bomb", () => Drop(SurvivorPickupKind.Bomb, new Vector2(120f, -90f))),
            };
        }

        private List<SurvivorDebugRow> PerfRows()
        {
            List<SurvivorDebugRow> rows = new()
            {
                SurvivorDebugRow.Toggle("Perf overlay", () => perfOverlay!.Visible, value => perfOverlay!.Visible = value),
                SurvivorDebugRow.Toggle("Auto-cast spells", () => spellController.AutoCast, value => spellController.AutoCast = value),
                SurvivorDebugRow.Toggle(
                    "Uncapped enemies",
                    () => spawnDirector.EnemyLimitOverride != null,
                    value => spawnDirector.EnemyLimitOverride = value ? int.MaxValue : null),
            };

            foreach (int count in StressCounts)
            {
                rows.Add(SurvivorDebugRow.Command($"Spawn {count} mixed", () =>
                {
                    spawnDirector.SpawnMixed(count);
                    return $"Spawned {count} enemies";
                }));
            }

            return rows;
        }

        private List<SurvivorDebugRow> AudioRows()
        {
            int count = SurvivorAudio.AllSounds.Count();
            return new List<SurvivorDebugRow>
            {
                SurvivorDebugRow.Choice("Play cue", () => debugSound.ToString(), direction =>
                {
                    debugSound = (SurvivorSound)(((int)debugSound + direction + count) % count);
                    SurvivorSounds.PlayAt(debugSound, player!.GlobalPosition);
                    return $"Playing {debugSound}";
                }),
                SurvivorDebugRow.Command("Replay cue", () =>
                {
                    SurvivorSounds.PlayAt(debugSound, player!.GlobalPosition);
                    return $"Playing {debugSound}";
                }),
                SurvivorDebugRow.Toggle("Layered music", () => music.Layered, value => music.Layered = value),
                SurvivorDebugRow.Toggle("Boss music layer", () => music.BossActive, value => music.BossActive = value),
            };
        }

        private List<SurvivorDebugRow> VoiceRows()
        {
            SurvivorSpeechCommandAdapter voice = spellController.Voice;
            SurvivorVoiceTuning tuning = voice.Tuning;
            return new List<SurvivorDebugRow>
            {
                SurvivorDebugRow.Toggle("Voice overlay", () => voiceOverlay!.Visible, value => voiceOverlay!.Visible = value),
                Tune("Min word confidence", () => tuning.MinWordConfidence, value => tuning.MinWordConfidence = value, 0.05f, 1f),
                Tune("Min mean confidence", () => tuning.MinMeanConfidence, value => tuning.MinMeanConfidence = value, 0.05f, 1f),
                Tune("Max extra words", () => tuning.MaxExtraWords, value => tuning.MaxExtraWords = (int)value, 1f, 5f),
                Tune("Min peak level", () => tuning.MinPeakLevel, value => tuning.MinPeakLevel = value, 0.005f, 0.5f),
                Tune("Stable partials", () => tuning.StablePartials, value => tuning.StablePartials = (int)value, 1f, 6f),
                Tune("Combo grace s", () => tuning.ComboGraceSeconds, value => tuning.ComboGraceSeconds = value, 0.1f, 2f),
                Tune("End silence s", () => tuning.EndSilenceSeconds, value => tuning.EndSilenceSeconds = value, 0.05f, 1.5f, 0.1f),
                Tune("Cast buffer s", () => tuning.CastBufferSeconds, value => tuning.CastBufferSeconds = value, 0.05f, 1f),
                SurvivorDebugRow.Command("Reset voice tuning", () =>
                {
                    voice.ResetTuning();
                    return "Voice tuning reset";
                }),
            };
        }

        private SurvivorDebugRow Tune(string label, Func<float> get, Action<float> set, float step, float maximum, float minimum = 0f)
        {
            string Text() => get().ToString("0.###", CultureInfo.InvariantCulture);
            return SurvivorDebugRow.Choice(label, Text, direction =>
            {
                set(Math.Clamp(MathF.Round((get() / step) + direction) * step, minimum, maximum));
                spellController.Voice.ApplyTuning();
                return $"{label} {Text()}";
            });
        }

        private static string ResetRecords()
        {
            SurvivorRecords.Reset();
            return "Best records reset";
        }

        private string HealFully()
        {
            playerHealth.Heal(playerHealth.MaxHealth);
            return "Healed";
        }

        private string AddDebugCombo()
        {
            for (int i = 0; i < ComboStep; i++)
                AddComboKill();

            return $"Combo {combo.Count}";
        }

        private string CurrentTime()
        {
            return SurvivorLocalization.Time((int)score.SurvivalTime);
        }

        private string Skip(float seconds)
        {
            score.Skip(Math.Max(0.1f, seconds));
            return $"Time {CurrentTime()}";
        }

        private string SkipToNextWave()
        {
            float next = (SurvivorWaves.Number(score.SurvivalTime) * SurvivorWaves.CycleSeconds) + 0.01f;
            Skip(next - score.SurvivalTime);
            return $"Wave {SurvivorWaves.Number(score.SurvivalTime)}";
        }

        private void KillAllEnemies()
        {
            if (SurvivorEnemyRegistry.Current is not SurvivorEnemyRegistry registry)
                return;

            foreach (SurvivorEnemyBase enemy in registry.Enemies.Where(enemy => enemy.IsAlive).ToList())
                enemy.TakeDamage(LethalDamage);
        }

        private string Drop(SurvivorPickupKind kind, Vector2 offset)
        {
            SurvivorPickup.Spawn(GetParent(), player!.GlobalPosition + offset, kind);
            return $"Dropped a {kind.ToString().ToLowerInvariant()}";
        }

        private string SpellLevelText(string spellId)
        {
            int level = spellController.SpellLevel(spellId);
            return level == 0 ? "Locked" : $"Lv {level}/{SurvivorSpellController.MaximumSpellLevel}";
        }

        private string RaiseSpell(SurvivorSpellDefinition spell, int direction)
        {
            if (direction < 0)
                return "Spell levels only go up";

            if (spellController.CanUnlockSpell(spell.Id))
                spellController.UnlockSpell(spell.Id);
            else if (spellController.CanLevelUpSpell(spell.Id))
                spellController.LevelUpSpell(spell.Id);

            return $"{spell.DisplayName} {SpellLevelText(spell.Id)}";
        }
    }
}
