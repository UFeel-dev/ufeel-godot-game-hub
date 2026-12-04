using System.Collections.Generic;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorSpawnDirector : Node2D
    {
        [Export] private SurvivorGameManager manager = null!;
        [Export] private SurvivorPlayerController player = null!;
        [Export] private SurvivorEnemyCatalog enemyCatalog = null!;
        [Export(PropertyHint.Range, "1,128,1,or_greater")] private int enemyLimit = 40;
        [Export(PropertyHint.Range, "0,60,0.1,or_greater")] private float initialEnemyDelay = 0.7f;
        [Export(PropertyHint.Range, "0.1,60,0.1,or_greater")] private float baseSpawnInterval = 3.1f;
        [Export(PropertyHint.Range, "0.1,60,0.1,or_greater")] private float minimumSpawnInterval = 1f;
        [Export(PropertyHint.Range, "0,1,0.001,or_greater")] private float spawnAccelerationPerSecond = 0.018f;
        [Export(PropertyHint.Range, "1,600,1,or_greater")] private float groupGrowthSeconds = 60f;

        private readonly RandomNumberGenerator random = new();
        private float enemyTimer;
        private bool wasPlaying;

        public bool SpawningEnabled { get; set; } = true;

        public int? EnemyLimitOverride { get; set; }

        public int EnemyLimit => EnemyLimitOverride ?? enemyLimit;

        public IReadOnlyList<SurvivorEnemyDefinition> EnemyTypes => enemyCatalog.Enemies;

        private static int LivingEnemies => SurvivorEnemyRegistry.Current?.Count ?? 0;

        public override void _Ready()
        {
            if (manager == null || player == null || enemyCatalog == null || enemyCatalog.Enemies.Count == 0 ||
                enemyLimit <= 0 ||
                !SurvivorValidation.IsNonNegative(initialEnemyDelay) ||
                !SurvivorValidation.IsPositive(baseSpawnInterval) ||
                !SurvivorValidation.IsPositive(minimumSpawnInterval) ||
                minimumSpawnInterval > baseSpawnInterval ||
                !SurvivorValidation.IsNonNegative(spawnAccelerationPerSecond) ||
                !SurvivorValidation.IsPositive(groupGrowthSeconds))
            {
                GD.PushError($"{nameof(SurvivorSpawnDirector)} needs valid references, a non-empty enemy catalog, and valid spawn settings.");
                SetProcess(false);
                return;
            }

            float totalSpawnWeight = 0f;
            foreach (SurvivorEnemyDefinition? enemy in enemyCatalog.Enemies)
            {
                if (enemy == null || enemy.Scene == null ||
                    !SurvivorValidation.IsPositive(enemy.SpawnWeight) ||
                    !SurvivorValidation.IsNonNegative(enemy.MinimumSpawnDistance) ||
                    !float.IsFinite(enemy.MaximumSpawnDistance) ||
                    enemy.MaximumSpawnDistance < enemy.MinimumSpawnDistance ||
                    !SurvivorValidation.IsNonNegative(enemy.MinimumSurvivalTime))
                {
                    GD.PushError($"{nameof(SurvivorEnemyCatalog)} contains an invalid enemy definition.");
                    SetProcess(false);
                    return;
                }

                totalSpawnWeight += enemy.SpawnWeight;
            }

            if (!float.IsFinite(totalSpawnWeight))
            {
                GD.PushError($"{nameof(SurvivorEnemyCatalog)} has a total spawn weight that is too large.");
                SetProcess(false);
                return;
            }

            random.Randomize();
        }

        public override void _Process(double delta)
        {
            if (!manager.IsRunInProgress)
            {
                wasPlaying = false;
                return;
            }

            if (!wasPlaying)
                BeginRun();

            if (!manager.IsPlaying)
                return;

            if (!SpawningEnabled || SurvivorWaves.IsBreak(manager.SurvivalTime))
            {
                enemyTimer = Mathf.Max(enemyTimer, 0.2f);
                return;
            }

            enemyTimer -= (float)delta;
            if (enemyTimer <= 0f)
            {
                int room = EnemyLimit - LivingEnemies;
                int groupSize = 1 + Mathf.FloorToInt(manager.SurvivalTime / groupGrowthSeconds);
                for (int i = 0; i < Mathf.Min(room, groupSize); i++)
                {
                    SurvivorEnemyDefinition? enemy = ChooseEnemy();
                    if (enemy != null)
                        Spawn(enemy);
                }

                enemyTimer = Mathf.Max(
                    minimumSpawnInterval,
                    baseSpawnInterval - (manager.SurvivalTime * spawnAccelerationPerSecond));
            }
        }

        public void SpawnNow(SurvivorEnemyDefinition enemy, int count)
        {
            for (int i = 0; i < count; i++)
                Spawn(enemy);
        }

        public void SpawnMixed(int count)
        {
            float totalWeight = 0f;
            foreach (SurvivorEnemyDefinition enemy in enemyCatalog.Enemies)
                totalWeight += enemy.SpawnWeight;

            for (int i = 0; i < count; i++)
            {
                float choice = random.RandfRange(0f, totalWeight);
                foreach (SurvivorEnemyDefinition enemy in enemyCatalog.Enemies)
                {
                    choice -= enemy.SpawnWeight;
                    if (choice <= 0f)
                    {
                        Spawn(enemy);
                        break;
                    }
                }
            }
        }

        public bool TrySpawnMinion(SurvivorEnemyDefinition enemy, Vector2 position)
        {
            if (LivingEnemies >= EnemyLimit)
                return false;

            SurvivorEnemyBase? instance = Spawn(enemy);
            if (instance == null)
                return false;

            instance.GlobalPosition = SurvivorArena.ClampInside(position, 80f);
            return true;
        }

        private void BeginRun()
        {
            enemyTimer = initialEnemyDelay;
            wasPlaying = true;
            SpawningEnabled = true;
        }

        private SurvivorEnemyDefinition? ChooseEnemy()
        {
            float totalWeight = 0f;
            foreach (SurvivorEnemyDefinition enemy in enemyCatalog.Enemies)
            {
                if (enemy.MinimumSurvivalTime <= manager.SurvivalTime)
                    totalWeight += enemy.SpawnWeight;
            }

            if (totalWeight <= 0f)
                return null;

            float choice = random.RandfRange(0f, totalWeight);
            foreach (SurvivorEnemyDefinition enemy in enemyCatalog.Enemies)
            {
                if (enemy.MinimumSurvivalTime > manager.SurvivalTime)
                    continue;

                choice -= enemy.SpawnWeight;
                if (choice <= 0f)
                    return enemy;
            }

            for (int i = enemyCatalog.Enemies.Count - 1; i >= 0; i--)
            {
                SurvivorEnemyDefinition enemy = enemyCatalog.Enemies[i];
                if (enemy.MinimumSurvivalTime <= manager.SurvivalTime)
                    return enemy;
            }

            return null;
        }

        private SurvivorEnemyBase? Spawn(SurvivorEnemyDefinition enemy)
        {
            Node enemyInstance = enemy.Scene!.Instantiate();
            if (enemyInstance is not SurvivorEnemyBase instance)
            {
                GD.PushError($"{nameof(SurvivorSpawnDirector)} enemy scenes must have a {nameof(SurvivorEnemyBase)} root.");
                enemyInstance.Free();
                return null;
            }

            float angle = random.RandfRange(0f, Mathf.Tau);
            float distance = random.RandfRange(enemy.MinimumSpawnDistance, enemy.MaximumSpawnDistance);
            instance.AddToGroup(SurvivorGameManager.EnemyGroup);
            instance.AddToGroup(SurvivorGameManager.RunEntityGroup);
            AddChild(instance);
            instance.GlobalPosition = SurvivorArena.ClampInside(player.GlobalPosition + (Vector2.FromAngle(angle) * distance), 80f);
            return instance;
        }
    }
}
