using System;
using System.Collections.Generic;
using GameHub.Common;
using GameHub.Hub;
using GameHub.Platform;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorGameManager : Node
    {
        public const string ManagerGroup = "SurvivorGameManager";
        public const string EnemyGroup = "SurvivorEnemies";
        public const string RunEntityGroup = "SurvivorRunEntities";

        private const float MaximumPickupMultiplier = 3f;

        [Export] private Node2D spawnPoint = null!;
        [Export] private SurvivorHealth playerHealth = null!;
        [Export] private SurvivorSpellController spellController = null!;
        [Export] private PackedScene experienceOrbScene = null!;
        [Export] private SurvivorUpgradeCatalog upgradeCatalog = null!;

        private readonly SurvivorScoreManager score = new();
        private readonly SurvivorRunProgression progression = new();
        private SurvivorUpgradeController? upgradeController;
        private SurvivorPlayerController? player;
        private SurvivorHud? hud;
        private SurvivorMenu? menu;
        private SurvivorMenu? pauseMenu;
        private SurvivorStatsMenu? statsMenu;
        private SurvivorUpgradeMenu? upgradeMenu;
        private IReadOnlyList<SurvivorUpgradeDefinition> currentUpgradeChoices = Array.Empty<SurvivorUpgradeDefinition>();
        private int pendingUpgrades;
        private float playerDamageCooldown;
        private float pickupRangeMultiplier = 1f;
        private float orbAttractionMultiplier = 1f;
        private SurvivorGameState state = SurvivorGameState.Menu;
        private bool gameEntered;

        public SurvivorGameState State => state;

        public bool IsPlaying => state == SurvivorGameState.Playing;

        public bool IsRunInProgress => state is SurvivorGameState.Playing or SurvivorGameState.UpgradeSelection;

        public float SurvivalTime => score.SurvivalTime;

        public int EnemiesDefeated => score.EnemiesDefeated;

        public int Level => progression.Level;

        public int Experience => progression.Experience;

        public int ExperienceToNextLevel => progression.ExperienceToNextLevel;

        public float PickupRangeMultiplier => pickupRangeMultiplier;

        public float OrbAttractionMultiplier => orbAttractionMultiplier;

        public event Action<SurvivorGameState>? StateChanged;

        public override void _EnterTree()
        {
            AddToGroup(ManagerGroup);
        }

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;
            if (spawnPoint == null || playerHealth == null || playerHealth.MaxHealth <= 0 ||
                spellController == null || experienceOrbScene == null || upgradeCatalog == null)
            {
                GD.PushError($"{nameof(SurvivorGameManager)} needs its spawn point, spell controller, experience orb scene, upgrade catalog, and player health with a positive maximum.");
                SetProcess(false);
                return;
            }

            try
            {
                upgradeController = new SurvivorUpgradeController(upgradeCatalog);
            }
            catch (ArgumentException exception)
            {
                GD.PushError(exception.Message);
                SetProcess(false);
                return;
            }

            playerHealth.Depleted += OnPlayerDepleted;
            spellController.UpgradeChoiceRequested += OnUpgradeChoiceRequested;
            spellController.SpellAvailabilityChanged += OnSpellAvailabilityChanged;
        }

        public override void _Process(double delta)
        {
            if (!gameEntered)
            {
                if (SceneLoader.Instance == null || PlayerScene.Name == SceneNames.Hub)
                    return;

                player = GetTree().GetFirstNodeInGroup(SurvivorPlayerController.PlayerGroup) as SurvivorPlayerController;
                if (player == null)
                {
                    GD.PushError($"{nameof(SurvivorGameManager)} could not find the 2D Survivor player.");
                    SetProcess(false);
                    return;
                }

                gameEntered = true;
                hud = new SurvivorHud(UiKit.Shared, this, playerHealth.MaxHealth, spellController.SpellDefinitions);
                OpenMenu("Survivor", "Start", "Hub");
            }

            hud?.SetGaze(player?.GazePoint, (float)delta);

            if (upgradeMenu != null)
            {
                int? upgrade = upgradeMenu.Tick((float)delta);
                if (upgrade.HasValue)
                    CompleteUpgrade(upgrade.Value);

                return;
            }

            if (statsMenu != null)
            {
                if (statsMenu.Tick())
                {
                    statsMenu.Close();
                    statsMenu = null;
                    OpenPauseMenu();
                }

                return;
            }

            if (pauseMenu != null)
            {
                int? selection = pauseMenu.Tick(GameTime.UnscaledDelta);
                if (selection.HasValue)
                    HandlePauseMenuSelection(selection.Value);

                return;
            }

            if (menu != null)
            {
                int? selection = menu.Tick((float)delta);
                if (selection == null)
                    return;

                menu.Close();
                menu = null;
                if (selection == 1)
                    GameFlow.ReturnToHub();
                else
                    StartGame();
                return;
            }

            if (!IsPlaying)
                return;

            if (UiFocus.IsFree && MenuKeys.Back())
            {
                PauseGame();
                return;
            }

            score.Tick((float)delta);
            playerDamageCooldown = Mathf.Max(0f, playerDamageCooldown - (float)delta);
            SurvivorHud activeHud = hud ?? throw new InvalidOperationException("The Survivor HUD has not been initialized.");
            activeHud.SetStats(score.SurvivalTime, score.Score, playerHealth.CurrentHealth, playerHealth.MaxHealth);
            activeHud.SetProgression(progression.Level, progression.Experience, progression.ExperienceToNextLevel);
            activeHud.SetEncounter(score.SurvivalTime);
            activeHud.SetControlMode(player!.IsMouseControl);
            activeHud.SetVoiceInput(spellController.IsVoiceInputEnabled);
            activeHud.SetTarget(SurvivorTargeting.FindNearestEnemy(player));
            foreach (SurvivorSpellDefinition spell in spellController.SpellDefinitions)
            {
                activeHud.SetSpellCooldown(
                    spell.Id,
                    spellController.CooldownRemaining(spell.Id),
                    spellController.CooldownDuration(spell.Id));
            }
        }

        public override void _ExitTree()
        {
            if (playerHealth != null)
                playerHealth.Depleted -= OnPlayerDepleted;

            if (spellController != null)
            {
                spellController.UpgradeChoiceRequested -= OnUpgradeChoiceRequested;
                spellController.SpellAvailabilityChanged -= OnSpellAvailabilityChanged;
            }

            spellController?.EndRun();
            HubServices.Clock.TimeScale = 1f;
            menu?.Close();
            pauseMenu?.Close();
            statsMenu?.Close();
            upgradeMenu?.Close();
        }

        public void DamagePlayer(int amount, Vector2 sourcePosition)
        {
            if (!IsPlaying || playerDamageCooldown > 0f || player!.Buffs.IsInvulnerable)
                return;

            playerDamageCooldown = 0.85f;
            player.ApplyHitKnockback(player.GlobalPosition - sourcePosition);
            GameSounds.Play(SoundCue.Hurt);
            int unabsorbedDamage = player.Buffs.AbsorbDamage(amount);
            if (unabsorbedDamage > 0)
                playerHealth.TakeDamage(unabsorbedDamage);
        }

        public void RegisterEnemyDefeated(Vector2 position, int experience)
        {
            if (!IsPlaying)
                return;

            score.RegisterEnemyDefeated();
            SurvivorExperienceOrb orb = experienceOrbScene.Instantiate<SurvivorExperienceOrb>();
            orb.Initialize(experience);
            orb.AddToGroup(RunEntityGroup);
            GetParent().AddChild(orb);
            orb.GlobalPosition = position;
        }

        public void CollectExperience(int amount)
        {
            if (!IsPlaying || upgradeMenu != null)
                return;

            pendingUpgrades += progression.AddExperience(amount);
            if (pendingUpgrades > 0)
                OpenNextUpgrade();
        }

        private async void StartGame()
        {
            if (player == null || hud == null)
                throw new InvalidOperationException("The Survivor game has not entered its room yet.");

            HubServices.Clock.TimeScale = 1f;
            pendingUpgrades = 0;
            pickupRangeMultiplier = 1f;
            orbAttractionMultiplier = 1f;
            progression.Reset();
            upgradeController!.Reset();
            ClearRunEntities();
            score.BeginRun();
            playerDamageCooldown = 0f;
            playerHealth.Reset();
            player.ResetForRun(spawnPoint.GlobalPosition);
            ChangeState(SurvivorGameState.Playing);
            hud.SetVisible(true);
            GameSounds.Play(SoundCue.Start);

            bool spellInputReady = await spellController.BeginRunAsync();
            if (!IsInsideTree() || !IsPlaying || spellInputReady)
                return;

            spellController.EndRun();
            ClearRunEntities();
            ChangeState(SurvivorGameState.Menu);
            hud.SetVisible(false);
            OpenMenu("Voice unavailable", "Retry", "Hub");
        }

        private void OnPlayerDepleted()
        {
            if (!IsPlaying)
                return;

            spellController!.EndRun();
            upgradeMenu?.Close();
            upgradeMenu = null;
            ChangeState(SurvivorGameState.GameOver);
            ClearRunEntities();
            hud!.SetVisible(false);
            OpenMenu("Defeat", "Retry", "Hub");
            GameSounds.Play(SoundCue.Fail);
        }

        private void OpenMenu(string heading, string primaryAction, string secondaryAction)
        {
            menu?.Close();
            menu = new SurvivorMenu(UiKit.Shared, this, heading, primaryAction, secondaryAction);
        }

        private void PauseGame()
        {
            spellController.PauseRun();
            HubServices.Clock.TimeScale = 0f;
            ChangeState(SurvivorGameState.Paused);
            hud?.SetTarget(null);
            PointerInput.ShowCursor(true);
            OpenPauseMenu();
        }

        private void OpenPauseMenu()
        {
            pauseMenu?.Close();
            pauseMenu = new SurvivorMenu(
                UiKit.Shared,
                this,
                "Pause",
                new[] { "Resume", "Stats", "Hub" },
                0);
        }

        private void HandlePauseMenuSelection(int selection)
        {
            pauseMenu?.Close();
            pauseMenu = null;
            switch (selection)
            {
                case 0:
                    HubServices.Clock.TimeScale = 1f;
                    ChangeState(SurvivorGameState.Playing);
                    spellController.ResumeRun();
                    PointerInput.ShowCursor(player?.IsMouseControl == true);
                    break;
                case 1:
                    statsMenu = new SurvivorStatsMenu(UiKit.Shared, this, CreateStatSnapshot());
                    break;
                case 2:
                    HubServices.Clock.TimeScale = 1f;
                    GameFlow.ReturnToHub();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(selection));
            }
        }

        private void ChangeState(SurvivorGameState next)
        {
            if (state == next)
                return;

            state = next;
            StateChanged?.Invoke(state);
        }

        private void OpenNextUpgrade()
        {
            if (pendingUpgrades <= 0 || !IsRunInProgress || hud == null || player == null)
                return;

            currentUpgradeChoices = upgradeController!.CreateChoices(CreateUpgradeContext(), 3);
            if (currentUpgradeChoices.Count == 0)
            {
                pendingUpgrades = 0;
                ResumeRunAfterUpgrade();
                return;
            }

            pendingUpgrades--;
            hud.SetTarget(null);
            spellController.PauseRun();
            ChangeState(SurvivorGameState.UpgradeSelection);
            upgradeMenu = new SurvivorUpgradeMenu(
                UiKit.Shared,
                this,
                currentUpgradeChoices,
                progression.Level,
                spellController.ChoosePrompt,
                CreateStatSnapshot());
        }

        private void OnUpgradeChoiceRequested()
        {
            if (upgradeMenu?.ConfirmSelection() is int selectedIndex)
                CompleteUpgrade(selectedIndex);
        }

        private void OnSpellAvailabilityChanged(SurvivorSpellDefinition definition, bool isUnlocked)
        {
            hud?.SetSpellUnlocked(definition.Id, isUnlocked);
        }

        private void CompleteUpgrade(int choiceIndex)
        {
            if ((uint)choiceIndex >= (uint)currentUpgradeChoices.Count)
                throw new ArgumentOutOfRangeException(nameof(choiceIndex));

            upgradeMenu?.Close();
            upgradeMenu = null;
            upgradeController!.Apply(currentUpgradeChoices[choiceIndex], CreateUpgradeContext());
            currentUpgradeChoices = Array.Empty<SurvivorUpgradeDefinition>();
            PointerInput.ShowCursor(player?.IsMouseControl == true);

            if (pendingUpgrades > 0)
            {
                OpenNextUpgrade();
                return;
            }

            ResumeRunAfterUpgrade();
        }

        private void ResumeRunAfterUpgrade()
        {
            if (state == SurvivorGameState.UpgradeSelection)
                ChangeState(SurvivorGameState.Playing);

            spellController.ResumeRun();
            PointerInput.ShowCursor(player?.IsMouseControl == true);
        }

        private SurvivorUpgradeContext CreateUpgradeContext()
        {
            return new SurvivorUpgradeContext(
                player ?? throw new InvalidOperationException("The Survivor player has not been initialized."),
                playerHealth,
                spellController,
                this);
        }

        public bool CanIncreasePickupRange(float increase)
        {
            return float.IsFinite(increase) && increase > 0f &&
                   pickupRangeMultiplier + increase <= MaximumPickupMultiplier;
        }

        public void IncreasePickupRange(float increase)
        {
            if (!CanIncreasePickupRange(increase))
                throw new ArgumentOutOfRangeException(nameof(increase));

            pickupRangeMultiplier += increase;
        }

        public bool CanIncreaseOrbAttraction(float increase)
        {
            return float.IsFinite(increase) && increase > 0f &&
                   orbAttractionMultiplier + increase <= MaximumPickupMultiplier;
        }

        public void IncreaseOrbAttraction(float increase)
        {
            if (!CanIncreaseOrbAttraction(increase))
                throw new ArgumentOutOfRangeException(nameof(increase));

            orbAttractionMultiplier += increase;
        }

        private void ClearRunEntities()
        {
            foreach (Node entity in GetTree().GetNodesInGroup(RunEntityGroup))
                entity.QueueFree();
        }

        private SurvivorStatSnapshot CreateStatSnapshot()
        {
            return new SurvivorStatSnapshot(
                playerHealth.CurrentHealth,
                playerHealth.MaxHealth,
                player?.MovementSpeed ?? 0f,
                spellController.DamageBonus,
                Mathf.RoundToInt((1f - spellController.CooldownMultiplier) * 100f),
                Mathf.RoundToInt((pickupRangeMultiplier - 1f) * 100f),
                Mathf.RoundToInt((orbAttractionMultiplier - 1f) * 100f),
                Mathf.RoundToInt((spellController.AreaMultiplier - 1f) * 100f),
                Mathf.RoundToInt((spellController.ProjectileSpeedMultiplier - 1f) * 100f),
                spellController.ProjectilePiercingBonus,
                score.EnemiesDefeated,
                Mathf.FloorToInt(score.SurvivalTime));
        }
    }
}
