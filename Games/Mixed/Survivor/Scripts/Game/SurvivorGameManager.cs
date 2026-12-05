using System;
using System.Collections.Generic;
using System.Linq;
using GameHub.Common;
using GameHub.EscapeRoom;
using GameHub.Hub;
using GameHub.Platform;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    public partial class SurvivorGameManager : Node
    {
        public const string ManagerGroup = "SurvivorGameManager";
        public const string EnemyGroup = "SurvivorEnemies";
        public const string RunEntityGroup = "SurvivorRunEntities";

        private const int UpgradeChoiceCount = 3;
        private const float PlayerDamageCooldown = 0.85f;
        private const float PlayerHurtShake = 0.6f;
        private const float HudTargetInterval = 0.1f;
        private const int DeathsPerFrame = 32;
        private const float DeathBurstRadius = 42f;
        private const float HeartbeatInterval = 0.85f;
        private const float AnnounceAfterSeconds = 5f;
        private const int RecentDeathCapacity = 32;
        private const float BossWarningSeconds = 10f;
        private const float BossVictoryDelay = 2.5f;
        private const float BossPhaseShake = 0.6f;
        private const string StageArgument = "--survivor-stage=";

        private static readonly Color DeathBurstColor = new(1f, 0.92f, 0.7f);

        [Export] private Node2D spawnPoint = null!;
        [Export] private SurvivorHealth playerHealth = null!;
        [Export] private SurvivorSpellController spellController = null!;
        [Export] private SurvivorUpgradeCatalog upgradeCatalog = null!;
        [Export] private SurvivorSpawnDirector spawnDirector = null!;
        [Export] private SurvivorCueLibrary cueLibrary = null!;
        [Export] private SurvivorStageCatalog stageCatalog = null!;

        private readonly SurvivorScoreManager score = new();
        private readonly SurvivorRunProgression progression = new();
        private SurvivorUpgradeController? upgradeController;
        private SurvivorPlayerController? player;
        private SurvivorHud? hud;
        private ISurvivorScreen? activeScreen;
        private Action? reopenScreen;
        private Action<int>? screenSelected;
        private IReadOnlyList<SurvivorUpgradeDefinition> currentUpgradeChoices = Array.Empty<SurvivorUpgradeDefinition>();
        private int pendingUpgrades;
        private int pendingChests;
        private float playerDamageCooldown;
        private SurvivorGameState state = SurvivorGameState.Menu;
        private bool gameEntered;
        private readonly SurvivorFloatingText floatingText = new() { Name = "FloatingText" };
        private readonly SurvivorBurst bursts = new() { Name = "Bursts" };
        private readonly SurvivorOrbField orbs = new() { Name = "Orbs" };
        private readonly SurvivorMusic music = new() { Name = "Music" };
        private readonly SurvivorEnemyProjectileField enemyProjectiles = new() { Name = "EnemyProjectiles" };
        private readonly SurvivorTelegraphField telegraphs = new() { Name = "Telegraphs" };
        private readonly SurvivorHazardField hazards = new() { Name = "Hazards" };
        private readonly HashSet<string> seenEnemies = new();
        private readonly Queue<(Vector2 Position, float Time)> recentDeaths = new();
        private readonly Queue<(Vector2 Position, int Experience, SurvivorSound Sound, bool Chest)> pendingDeaths = new();
        private SurvivorEnemyBase? hudTarget;
        private float hudTargetTimer;
        private float heartbeatTimer;
        private SurvivorStageDefinition stage = null!;
        private SurvivorBossBase? boss;
        private bool bossWarned;
        private bool bossDefeated;
        private int bossIndex;
        private float bossDefeatedTime;

        public SurvivorRunStats Stats { get; } = new();

        public SurvivorSpellStats SpellStats { get; } = new();

        public bool IsPlaying => state == SurvivorGameState.Playing;

        public bool IsRunInProgress =>
            state is SurvivorGameState.Playing or SurvivorGameState.UpgradeSelection or SurvivorGameState.Paused;

        public float SurvivalTime => score.SurvivalTime;

        public SurvivorSpawnDirector SpawnDirector => spawnDirector;

        public SurvivorStageDefinition Stage => stage;

        public bool IsBossFight => boss != null && IsInstanceValid(boss) && boss.IsAlive;

        public override void _EnterTree()
        {
            AddToGroup(ManagerGroup);
        }

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;
            if (spawnPoint == null || playerHealth == null || playerHealth.MaxHealth <= 0 ||
                spellController == null || upgradeCatalog == null || spawnDirector == null || cueLibrary == null ||
                stageCatalog == null || stageCatalog.Stages.Count == 0)
            {
                GD.PushError($"{nameof(SurvivorGameManager)} needs its spawn point, spell controller, spawn director, upgrade catalog, cue library, stages, and player health with a positive maximum.");
                SetProcess(false);
                return;
            }

            foreach (SurvivorStageDefinition? candidate in stageCatalog.Stages)
            {
                string? stageError = candidate == null ? "it is empty" : candidate.ValidationError();
                if (stageError != null)
                {
                    GD.PushError($"Survivor stage '{candidate?.Id}' is invalid: {stageError}.");
                    SetProcess(false);
                    return;
                }
            }

            stage = StageFromArguments() ??
                stageCatalog.Stages.FirstOrDefault(candidate => candidate.Id == SurvivorMetaProgress.LastStage && SurvivorMetaProgress.IsUnlocked(candidate)) ??
                stageCatalog.Stages[0];

            try
            {
                upgradeController = new SurvivorUpgradeController(
                    upgradeCatalog,
                    spellController.BaseSpellDefinitions.Select(SurvivorSpellLevelUpgradeEffect.CreateDefinition)
                        .Concat(spellController.Evolutions.Select(SurvivorEvolutionUpgradeEffect.CreateDefinition)));
            }
            catch (ArgumentException exception)
            {
                GD.PushError(exception.Message);
                SetProcess(false);
                return;
            }

            SelectStage(stage);

            AddChild(new SurvivorEnemyRegistry { Name = "EnemyRegistry" });
            AddChild(new SurvivorAudio { Name = "Audio", Library = cueLibrary });
            AddChild(music);
            AddChild(hazards);
            AddChild(telegraphs);
            AddChild(orbs);
            AddChild(enemyProjectiles);
            AddChild(bursts);
            AddChild(floatingText);
            playerHealth.Depleted += OnPlayerDepleted;
            spellController.SetUpgradeChoices(upgradeCatalog.Upgrades);
            spellController.ChoiceVoiceRecognized += OnChoiceVoiceRecognized;
            spellController.CastDenied += OnCastDenied;
            spellController.SpellChanged += OnSpellChanged;
            UFeelAPI.SpeechToText.LanguageChanged += OnLanguageChanged;
            GamePause.UseCustomPause(OnFocusLost);
        }

        public override void _Process(double delta)
        {
            if (!gameEntered && !TryEnterGame())
                return;

            float unscaledDelta = GameTime.UnscaledDelta;
            if (IsBenchmark)
                TickBenchmark();
            else if (isSimulation)
                TickSimulation((float)delta);

            perfOverlay!.Tick(unscaledDelta);
            voiceOverlay!.Tick();
            UpdateTimeScale(unscaledDelta);
            hud!.SetGaze(player!.GazePoint, unscaledDelta);
            hud.Tick(unscaledDelta);
            TickMusic(unscaledDelta);

            if (activeScreen != null)
            {
                if (activeScreen is SurvivorUpgradeMenu && FrameInput.KeyDown(Key.R) && TryShuffle())
                    return;

                int? selection = activeScreen.Tick(unscaledDelta);
                if (selection.HasValue)
                    screenSelected!(selection.Value);

                return;
            }

            if (!IsPlaying)
                return;

            if (TryOpenDebugMenu())
                return;

            if (UiFocus.IsFree && MenuKeys.Back())
            {
                PauseGame();
                return;
            }

            float deltaTime = (float)delta;
            score.Tick(deltaTime);
            combo.Tick(deltaTime);
            playerDamageCooldown = Mathf.Max(0f, playerDamageCooldown - deltaTime);
            ProcessDeaths();
            UpdateWaveEvent();
            bool timeUp = stage.Boss == null && !stage.Endless && score.SurvivalTime >= stage.DurationSeconds;
            if ((timeUp || UpdateBoss(deltaTime)) && !IsBenchmark)
            {
                EndRun(victory: true);
                return;
            }

            RefreshHud();
            TickHeartbeat(deltaTime);
        }

        private void SelectStage(SurvivorStageDefinition selected)
        {
            stage = selected;
            if (SurvivorArena.Current != null && stage.Theme != null)
                SurvivorArena.Current.Theme = stage.Theme;
        }

        private SurvivorStageDefinition? StageFromArguments()
        {
            foreach (string argument in OS.GetCmdlineUserArgs())
            {
                if (!argument.StartsWith(StageArgument, StringComparison.Ordinal))
                    continue;

                string id = argument[StageArgument.Length..];
                SurvivorStageDefinition? found = stageCatalog.Stages.FirstOrDefault(candidate => candidate.Id == id);
                if (found == null)
                    GD.PushWarning($"No Survivor stage has the id '{id}'.");

                return found;
            }

            return null;
        }

        private static string BossName(SurvivorEnemyBase enemy)
        {
            return (enemy.Definition?.DisplayNameFor(UFeelAPI.SpeechToText.Language) ?? "Boss").ToUpperInvariant();
        }

        private bool UpdateBoss(float deltaTime)
        {
            if (IsBossFight)
            {
                hud!.SetBoss(BossName(boss!), boss!.HealthRatio);
                return false;
            }

            if (boss != null || bossDefeated)
            {
                if (boss != null)
                {
                    boss = null;
                    bossesDefeated++;
                    bossDefeated = true;
                    bossWarned = false;
                    hud!.SetBoss(null, 0f);
                    music.BossActive = false;
                }

                if (!stage.Endless)
                {
                    bossDefeatedTime += deltaTime;
                    return bossDefeatedTime >= BossVictoryDelay;
                }

                bossDefeated = false;
            }

            SurvivorEnemyDefinition? next = stage.BossAt(bossIndex);
            if (next == null)
                return false;

            float time = score.SurvivalTime;
            float bossTime = stage.BossTime(bossIndex);
            if (!bossWarned && time >= bossTime - BossWarningSeconds)
            {
                bossWarned = true;
                hud!.ShowBanner(SurvivorLocalization.Text("BOSS INCOMING", "BOSS EN APPROCHE"), UiTheme.Danger);
                SurvivorSounds.Play(SurvivorSound.WaveHorn);
            }

            if (time < bossTime)
                return false;

            bossIndex++;
            boss = spawnDirector.SpawnBoss(next) as SurvivorBossBase;
            if (boss == null)
                GD.PushError($"Survivor stage '{stage.Id}' names a boss whose scene is not a {nameof(SurvivorBossBase)}.");
            else
                music.BossActive = true;

            return false;
        }

        private void TickMusic(float unscaledDelta)
        {
            float intensity = IsRunInProgress
                ? SurvivorMusic.Intensity(SurvivorEnemyRegistry.Current?.Count ?? 0, playerHealth.CurrentHealth == 1)
                : 0f;
            music.Tick(unscaledDelta, intensity, state is SurvivorGameState.Paused or SurvivorGameState.UpgradeSelection);
        }

        private void TickHeartbeat(float deltaTime)
        {
            heartbeatTimer -= deltaTime;
            if (playerHealth.CurrentHealth != 1 || heartbeatTimer > 0f)
                return;

            heartbeatTimer = HeartbeatInterval;
            SurvivorSounds.Play(SurvivorSound.Heartbeat);
        }

        public override void _ExitTree()
        {
            if (playerHealth != null)
                playerHealth.Depleted -= OnPlayerDepleted;

            if (spellController != null)
            {
                spellController.ChoiceVoiceRecognized -= OnChoiceVoiceRecognized;
                spellController.CastDenied -= OnCastDenied;
                spellController.SpellChanged -= OnSpellChanged;
                spellController.EndRun();
            }

            UFeelAPI.SpeechToText.LanguageChanged -= OnLanguageChanged;
            GamePause.ReleaseCustomPause(OnFocusLost);
            HubServices.Clock.TimeScale = 1f;
            activeScreen?.Close();
        }

        private void OnFocusLost()
        {
            if (state == SurvivorGameState.Playing && activeScreen == null)
                PauseGame();
        }

        private void OnLanguageChanged()
        {
            hud?.RefreshLanguage();
            reopenScreen?.Invoke();
        }

        public void DamagePlayer(int amount, Vector2 sourcePosition)
        {
            if (!IsPlaying || playerDamageCooldown > 0f || player!.Buffs.IsInvulnerable || debugGodMode)
                return;

            playerDamageCooldown = PlayerDamageCooldown;
            player.ApplyHitKnockback(player.GlobalPosition - sourcePosition);
            player.Shake(PlayerHurtShake);
            SurvivorSounds.Play(SurvivorSound.PlayerHurt);
            bool shielded = player.Buffs.Shield > 0;
            int unabsorbedDamage = player.Buffs.AbsorbDamage(amount);
            if (shielded && player.Buffs.Shield == 0)
                SurvivorSounds.Play(SurvivorSound.ShieldBreak);

            if (unabsorbedDamage > 0)
                playerHealth.TakeDamage(unabsorbedDamage);
        }

        public void AnnounceEnemy(SurvivorEnemyDefinition definition)
        {
            if (!seenEnemies.Add(definition.DisplayName) || score.SurvivalTime < AnnounceAfterSeconds || hud == null)
                return;

            hud.ShowBanner(definition.DisplayNameFor(UFeelAPI.SpeechToText.Language).ToUpperInvariant(), UiTheme.Danger);
        }

        public IEnumerable<Vector2> RecentDeathsNear(Vector2 center, float radius, float maxAge)
        {
            float since = score.SurvivalTime - maxAge;
            foreach ((Vector2 position, float time) in recentDeaths)
            {
                if (time >= since && position.DistanceSquaredTo(center) <= radius * radius)
                    yield return position;
            }
        }

        public void AnnounceBossPhase(SurvivorBossBase phasedBoss)
        {
            string name = BossName(phasedBoss);
            hud?.ShowBanner($"{name} - PHASE {phasedBoss.Phase + 1}", UiTheme.Danger);
            player?.Shake(BossPhaseShake);
        }

        public void AnnounceElite(SurvivorEnemyDefinition definition, SurvivorEliteModifier modifier)
        {
            string name = definition.DisplayNameFor(UFeelAPI.SpeechToText.Language);
            string text = SurvivorLocalization.Text($"Elite - {SurvivorElites.Name(modifier)} {name}", $"Élite - {name} {SurvivorElites.Name(modifier)}");
            hud?.ShowBanner(text.ToUpperInvariant(), SurvivorElites.Color(modifier));
        }

        public void EnqueueDeath(Vector2 position, int experience, SurvivorSound sound, bool chest)
        {
            if (!IsRunInProgress)
                return;

            pendingDeaths.Enqueue((position, experience, sound, chest));
            recentDeaths.Enqueue((position, score.SurvivalTime));
            if (recentDeaths.Count > RecentDeathCapacity)
                recentDeaths.Dequeue();
        }

        private void ProcessDeaths()
        {
            for (int i = 0; i < DeathsPerFrame && pendingDeaths.Count > 0; i++)
            {
                (Vector2 position, int experience, SurvivorSound sound, bool chest) = pendingDeaths.Dequeue();
                if (chest)
                {
                    elitesDefeated++;
                    SurvivorPickup.Spawn(GetParent(), position, SurvivorPickupKind.Chest);
                }

                SurvivorBurst.Spawn(position, DeathBurstRadius, DeathBurstColor);
                SurvivorSounds.PlayAt(sound, position);
                RegisterKillRewards(position, experience);
                score.RegisterEnemyDefeated(combo.ScoreMultiplier);
                SpawnOrb(position, experience);
            }

            SurvivorPerfCounters.QueuedDeaths = pendingDeaths.Count;
        }

        public void CollectExperience(int amount)
        {
            if (!IsRunInProgress)
                return;

            int multiplier = waveEvent == SurvivorWaveEvent.DoubleExperience ? 2 : 1;
            pendingUpgrades += progression.AddExperience(Math.Max(1, Mathf.RoundToInt(amount * multiplier * experienceMultiplier)));
            if (IsPlaying)
                OpenNextUpgrade();
        }

        private bool TryEnterGame()
        {
            float? benchmarkSeconds = BenchmarkSeconds();
            if (benchmarkSeconds == null && !SimulationRequested && PreviewRequest() == null && (SceneLoader.Instance == null || PlayerScene.Name == SceneNames.Hub))
                return false;

            player = GetTree().GetFirstNodeInGroup(SurvivorPlayerController.PlayerGroup) as SurvivorPlayerController;
            if (player == null)
            {
                GD.PushError($"{nameof(SurvivorGameManager)} could not find the 2D Survivor player.");
                SetProcess(false);
                return false;
            }

            gameEntered = true;
            orbs.Initialize(this, player);
            enemyProjectiles.Initialize(this, player);
            telegraphs.Initialize(this);
            hazards.Initialize(this);
            hud = new SurvivorHud(UiKit.Shared, this, playerHealth.MaxHealth, spellController.SpellDefinitions, spellController.HudName, spell => spellController.IsEvolution(spell.Id));
            perfOverlay = new SurvivorPerfOverlay(UiKit.Shared, this);
            voiceOverlay = new SurvivorVoiceDebugOverlay(UiKit.Shared, this, spellController.Voice);
            if (SimulationRequested)
            {
                StartSimulation();
                return true;
            }

            if (benchmarkSeconds is float seconds)
            {
                StartBenchmark(seconds);
                return true;
            }

            if (PreviewRequest() is string preview)
            {
                StartPreview(preview);
                return true;
            }

            OpenMainMenu();
            return true;
        }

        private void UpdateTimeScale(float unscaledDelta)
        {
            slowMotionRemaining = Mathf.Max(0f, slowMotionRemaining - unscaledDelta);
            if (!UiFocus.IsFree)
                return;

            float timeScale = (slowMotionRemaining > 0f ? SlowMotionScale : 1f) * debugSpeed;
            if (state is SurvivorGameState.Paused or SurvivorGameState.UpgradeSelection)
                timeScale = 0f;

            HubServices.Clock.TimeScale = timeScale;
        }

        private void RefreshHud()
        {
            SurvivorHud activeHud = hud!;
            activeHud.SetStats(score.SurvivalTime, score.Score, playerHealth.CurrentHealth, playerHealth.MaxHealth);
            activeHud.SetProgression(progression.Level, progression.Experience, progression.ExperienceToNextLevel);
            activeHud.SetWave(score.SurvivalTime, waveEvent);
            activeHud.SetCombo(combo.Count);
            activeHud.SetControlMode(player!.IsMouseControl);
            activeHud.SetVoiceInput(spellController.IsVoiceInputEnabled);
            hudTargetTimer -= GameTime.UnscaledDelta;
            if (hudTargetTimer <= 0f || hudTarget is not { IsAlive: true, RegistryIndex: >= 0 })
            {
                hudTargetTimer = HudTargetInterval;
                hudTarget = SurvivorTargeting.FindNearestEnemy(player);
            }

            activeHud.SetTarget(hudTarget);
            foreach (SurvivorSpellDefinition spell in spellController.SpellDefinitions)
            {
                activeHud.SetSpellCooldown(
                    spell.Id,
                    spellController.CooldownRemaining(spell.Id),
                    spellController.CooldownDuration(spell.Id));
            }
        }

        private async void StartGame()
        {
            BeginRunState();
            System.Threading.Tasks.Task<bool> starting = spellController.BeginRunAsync();
            ApplyMeta();
            bool spellInputReady = await starting;
            if (!IsInsideTree() || !IsPlaying || spellInputReady)
                return;

            spellController.EndRun();
            ClearRunEntities();
            state = SurvivorGameState.Menu;
            music.Layered = false;
            hud!.SetVisible(false);
            OpenRunMenu(() => (SurvivorLocalization.Text("Voice unavailable", "Voix indisponible"), RetryText(), string.Empty));
        }

        private void BeginRunState()
        {
            ResetMetaRun();
            boss = null;
            bossWarned = false;
            bossDefeated = false;
            bossIndex = 0;
            bossDefeatedTime = 0f;
            music.BossActive = false;
            music.Play(stage.Music);
            hud!.SetBoss(null, 0f);
            pendingUpgrades = 0;
            pendingChests = 0;
            playerDamageCooldown = 0f;
            ResetRewards();
            Stats.Reset();
            SpellStats.Reset();
            progression.Reset();
            upgradeController!.Reset();
            ClearRunEntities();
            score.BeginRun();
            playerHealth.Reset();
            player!.ResetForRun(spawnPoint.GlobalPosition);
            state = SurvivorGameState.Playing;
            hud!.SetVisible(true);
            hud.ShowBanner(stage.DisplayNameFor(UFeelAPI.SpeechToText.Language).ToUpperInvariant(), UiTheme.Accent);
            GameSounds.Play(SoundCue.Start);
        }

        private void OnPlayerDepleted()
        {
            if (IsPlaying && !TryUseSecondChance())
                EndRun(victory: false);
        }

        private void EndRun(bool victory)
        {
            if (isSimulation)
            {
                EndSimulation(victory);
                return;
            }

            spellController.EndRun();
            state = SurvivorGameState.GameOver;
            ClearRunEntities();
            music.Layered = false;
            hud!.SetVisible(false);
            int seconds = Mathf.FloorToInt(score.SurvivalTime);
            bool isNewBest = SurvivorRecords.Submit(score.Score, seconds);
            int essence = AwardEssence(victory, seconds);
            bool endless = stage.Endless;
            int finalScore = score.Score;
            string? topSpellId = SpellStats.ByDamage.Select(entry => entry.SpellId).FirstOrDefault();
            int topDamage = topSpellId == null ? 0 : SpellStats.For(topSpellId)!.Damage;
            OpenRunMenu(() =>
            {
                string heading = SurvivorLocalization.Text("Defeat", "Défaite");
                if (victory)
                    heading = SurvivorLocalization.Text("Victory", "Victoire");
                else if (endless)
                    heading = SurvivorLocalization.Text("Run over", "Fin de partie");

                string? topName = topSpellId == null ? null : spellController.HudName(spellController.Definition(topSpellId));
                string summary = SurvivorLocalization.RunSummary(finalScore, seconds, isNewBest, topName, topDamage) +
                    "\n" + SurvivorLocalization.Text($"+{essence} essence, {SurvivorMetaProgress.Essence} in total", $"+{essence} essence, {SurvivorMetaProgress.Essence} au total");
                return (heading, RetryText(), summary);
            });
            SurvivorSounds.Play(victory ? SurvivorSound.Victory : SurvivorSound.Defeat);
        }

        private void PauseGame()
        {
            state = SurvivorGameState.Paused;
            hud!.SetTarget(null);
            OpenPauseMenu();
        }

        private void OpenPauseMenu(int selected = 0)
        {
            string[] actions =
            {
                SurvivorLocalization.Text("Resume", "Reprendre"),
                "Stats",
                SettingsText(),
                SurvivorLocalization.Text("Hub", "Accueil"),
                ExitText(),
            };
            SurvivorMenu menu = new(UiKit.Shared, this, "Pause", actions, 0, selected: selected);
            OpenScreen(menu, selection =>
            {
                switch (selection)
                {
                    case 0:
                        CloseScreen();
                        state = SurvivorGameState.Playing;
                        break;
                    case 1:
                        OpenScreen(new SurvivorStatsMenu(UiKit.Shared, this, CreateStatsSnapshot()), _ => OpenPauseMenu(1));
                        break;
                    case 2:
                        OpenScreen(new SurvivorSettingsMenu(UiKit.Shared, this), _ => OpenPauseMenu(2));
                        break;
                    case 3:
                        CloseScreen();
                        LeaveToHub();
                        break;
                    case 4:
                        CloseScreen();
                        ExitGame();
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(selection));
                }
            });
            reopenScreen = () => OpenPauseMenu(menu.Selected);
        }

        private static string SettingsText()
        {
            return SurvivorLocalization.Text("Settings", "Param\u00e8tres");
        }

        private static string ExitText()
        {
            return SurvivorLocalization.Text("Exit", "Quitter");
        }

        private void ExitGame()
        {
            spellController.EndRun();
            state = SurvivorGameState.Menu;
            HubServices.Clock.TimeScale = 1f;
            GameFlow.Quit();
        }

        private void LeaveToHub()
        {
            spellController.EndRun();
            state = SurvivorGameState.Menu;
            HubServices.Clock.TimeScale = 1f;
            GameFlow.ReturnToHub();
        }

        private void OpenScreen(ISurvivorScreen screen, Action<int> onSelected)
        {
            activeScreen?.Close();
            activeScreen = screen;
            screenSelected = onSelected;
            reopenScreen = null;
            PointerInput.ShowCursor(true);
        }

        private void CloseScreen()
        {
            activeScreen?.Close();
            activeScreen = null;
            screenSelected = null;
            reopenScreen = null;
            PointerInput.ShowCursor(player?.IsMouseControl == true);
        }

        private void OpenNextUpgrade()
        {
            if (pendingChests > 0 || pendingUpgrades > 0)
            {
                bool chest = pendingChests > 0;
                currentUpgradeChoices = chest
                    ? upgradeController!.CreateChoices(CreateUpgradeContext(), UpgradeChoiceCount, definition => definition.Effect is SurvivorSpellLevelUpgradeEffect)
                    : upgradeController!.CreateChoices(CreateUpgradeContext(), UpgradeChoiceCount);
                if (chest && currentUpgradeChoices.Count == 0)
                    currentUpgradeChoices = upgradeController.CreateChoices(CreateUpgradeContext(), UpgradeChoiceCount);

                if (currentUpgradeChoices.Count > 0)
                {
                    if (chest)
                        pendingChests--;
                    else
                        pendingUpgrades--;

                    hud!.SetTarget(null);
                    state = SurvivorGameState.UpgradeSelection;
                    List<SurvivorUpgradeCard> cards = currentUpgradeChoices.Select(CreateUpgradeCard).ToList();
                    spellController.ResetVoice();
                    OpenScreen(
                        new SurvivorUpgradeMenu(
                            UiKit.Shared,
                            this,
                            cards,
                            progression.Level,
                            spellController.ChoosePrompt,
                            CreateStatsSnapshot(),
                            ShufflePrompt()),
                        CompleteUpgrade);
                    return;
                }
            }

            pendingUpgrades = 0;
            pendingChests = 0;
            spellController.ResetVoice();
            if (state == SurvivorGameState.UpgradeSelection)
            {
                CloseScreen();
                state = SurvivorGameState.Playing;
                LevelUpBurst();
            }
        }

        private void OnSpellChanged(SurvivorSpellDefinition definition)
        {
            hud?.SetSpellLevel(definition.Id, spellController.SpellLevel(definition.Id));
        }

        private void OnChoiceVoiceRecognized(IReadOnlyList<string> commandIds)
        {
            if (activeScreen is SurvivorUpgradeMenu && commandIds.Contains(SurvivorSpellController.ShuffleVoiceId) && TryShuffle())
                return;

            if (activeScreen is SurvivorUpgradeMenu upgradeMenu &&
                upgradeMenu.HandleVoice(commandIds, SurvivorSpellController.ChooseVoiceId) is int selectedIndex)
            {
                CompleteUpgrade(selectedIndex);
            }
        }

        private void OnCastDenied(SurvivorSpellDefinition definition)
        {
            hud?.FlashSpell(definition.Id);
        }

        private SurvivorUpgradeCard CreateUpgradeCard(SurvivorUpgradeDefinition definition)
        {
            string? spellId = definition.Effect?.SpellId;
            if (spellId == null)
            {
                string name = SpeechNormalizer.Normalize(definition.DisplayNameFor(UFeelAPI.SpeechToText.Language));
                return new SurvivorUpgradeCard(definition, SurvivorSpellController.UpgradeVoiceId(definition.Id), new[] { name }, 0);
            }

            int level = definition.Effect is SurvivorSpellLevelUpgradeEffect ? spellController.SpellLevel(spellId) : 0;
            return new SurvivorUpgradeCard(definition, spellId, spellController.SpokenPhrases(spellId), level);
        }

        private void CompleteUpgrade(int choiceIndex)
        {
            if ((uint)choiceIndex >= (uint)currentUpgradeChoices.Count)
                throw new ArgumentOutOfRangeException(nameof(choiceIndex));

            upgradeController!.Apply(currentUpgradeChoices[choiceIndex], CreateUpgradeContext());
            currentUpgradeChoices = Array.Empty<SurvivorUpgradeDefinition>();
            OpenNextUpgrade();
        }

        private SurvivorUpgradeContext CreateUpgradeContext()
        {
            return new SurvivorUpgradeContext(Stats, playerHealth, spellController, score);
        }

        private void SpawnOrb(Vector2 position, int experience)
        {
            orbs.Spawn(position, experience);
        }

        private void ClearRunEntities()
        {
            foreach (Node entity in GetTree().GetNodesInGroup(RunEntityGroup))
                entity.QueueFree();

            floatingText.Clear();
            bursts.Clear();
            enemyProjectiles.Clear();
            telegraphs.Clear();
            hazards.Clear();
            seenEnemies.Clear();
            recentDeaths.Clear();
            orbs.Clear();
            pendingDeaths.Clear();
        }

        private SurvivorStatsSnapshot CreateStatsSnapshot()
        {
            List<(SurvivorStat, float)> stats = SurvivorRunStats.Stats.Select(stat => (stat, Stats.Bonus(stat))).ToList();
            List<SurvivorSpellLine> spells = new();
            foreach (SurvivorSpellDefinition spell in spellController.SpellDefinitions)
            {
                int level = spellController.SpellLevel(spell.Id);
                if (level == 0)
                    continue;

                SurvivorSpellStats.Entry? entry = SpellStats.For(spell.Id);
                spells.Add(new SurvivorSpellLine(
                    spellController.HudName(spell),
                    spell.IconColor,
                    level,
                    spellController.IsEvolution(spell.Id),
                    entry?.Damage ?? 0,
                    entry?.Kills ?? 0,
                    entry?.Casts ?? 0));
            }

            spells.Sort((first, second) => second.Damage != first.Damage ? second.Damage.CompareTo(first.Damage) : second.Casts.CompareTo(first.Casts));
            return new SurvivorStatsSnapshot(
                playerHealth.CurrentHealth,
                playerHealth.MaxHealth,
                progression.Level,
                score.EnemiesDefeated,
                Mathf.FloorToInt(score.SurvivalTime),
                score.Score,
                stats,
                spells);
        }

        private static string RetryText()
        {
            return SurvivorLocalization.Text("Retry", "Recommencer");
        }
    }
}
