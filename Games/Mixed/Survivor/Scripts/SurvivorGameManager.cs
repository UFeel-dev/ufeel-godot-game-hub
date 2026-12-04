using System;
using GameHub.Common;
using GameHub.Hub;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorGameManager : Node
    {
        public const string ManagerGroup = "SurvivorGameManager";

        [Export] private Node2D spawnPoint = null!;
        [Export] private SurvivorHealth playerHealth = null!;
        [Export] private SurvivorSpellController spellController = null!;

        private readonly SurvivorScoreManager score = new();
        private SurvivorPlayerController? player;
        private SurvivorHud? hud;
        private SurvivorMenu? menu;
        private SurvivorGameState state = SurvivorGameState.Menu;
        private bool gameEntered;

        public SurvivorGameState State => state;

        public bool IsPlaying => state == SurvivorGameState.Playing;

        public float SurvivalTime => score.SurvivalTime;

        public int EnemiesDefeated => score.EnemiesDefeated;

        public event Action<SurvivorGameState>? StateChanged;

        public override void _EnterTree()
        {
            AddToGroup(ManagerGroup);
        }

        public override void _Ready()
        {
            if (spawnPoint == null || playerHealth == null || spellController == null)
            {
                GD.PushError($"{nameof(SurvivorGameManager)} needs its spawn point, player health, and spell controller assigned.");
                SetProcess(false);
                return;
            }

            playerHealth.Depleted += OnPlayerDepleted;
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

            score.Tick((float)delta);
            SurvivorHud activeHud = hud ?? throw new InvalidOperationException("The Survivor HUD has not been initialized.");
            activeHud.SetStats(score.SurvivalTime, score.Score, playerHealth.CurrentHealth);
            foreach (SurvivorSpellDefinition spell in spellController.SpellDefinitions)
                activeHud.SetSpellCooldown(spell.Id, spellController.CooldownRemaining(spell.Id));
        }

        public override void _ExitTree()
        {
            if (playerHealth != null)
                playerHealth.Depleted -= OnPlayerDepleted;

            spellController?.EndRun();
            menu?.Close();
        }

        public void DamagePlayer(int amount)
        {
            if (IsPlaying)
                playerHealth.TakeDamage(amount);
        }

        public void RegisterEnemyDefeated()
        {
            if (IsPlaying)
                score.RegisterEnemyDefeated();
        }

        private async void StartGame()
        {
            if (player == null || hud == null)
                throw new InvalidOperationException("The Survivor game has not entered its room yet.");

            score.BeginRun();
            playerHealth.Reset();
            player.ResetForRun(spawnPoint.GlobalPosition);
            ChangeState(SurvivorGameState.Playing);
            hud.SetVisible(true);
            GameSounds.Play(SoundCue.Start);
            await spellController.BeginRunAsync();
        }

        private void OnPlayerDepleted()
        {
            if (!IsPlaying)
                return;

            spellController!.EndRun();
            ChangeState(SurvivorGameState.GameOver);
            hud!.SetVisible(false);
            OpenMenu("Run over", "Retry", "Hub");
            GameSounds.Play(SoundCue.Fail);
        }

        private void OpenMenu(string heading, string primaryAction, string secondaryAction)
        {
            menu?.Close();
            menu = new SurvivorMenu(UiKit.Shared, this, heading, primaryAction, secondaryAction);
        }

        private void ChangeState(SurvivorGameState next)
        {
            if (state == next)
                return;

            state = next;
            StateChanged?.Invoke(state);
        }
    }
}
