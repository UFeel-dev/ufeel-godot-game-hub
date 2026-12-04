using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorSpawnDirector : Node2D
    {
        public const float EncounterCycleSeconds = 45f;
        public const float BreatherDurationSeconds = 5f;

        [Export] private SurvivorGameManager manager = null!;
        [Export] private SurvivorPlayerController player = null!;
        [Export] private SurvivorEnemyCatalog enemyCatalog = null!;
        [Export(PropertyHint.Range, "1,128,1,or_greater")] private int enemyLimit = 16;
        [Export(PropertyHint.Range, "0,60,0.1,or_greater")] private float initialEnemyDelay = 0.7f;
        [Export(PropertyHint.Range, "0.1,60,0.1,or_greater")] private float baseSpawnInterval = 3.1f;
        [Export(PropertyHint.Range, "0.1,60,0.1,or_greater")] private float minimumSpawnInterval = 1f;
        [Export(PropertyHint.Range, "0,1,0.001,or_greater")] private float spawnAccelerationPerSecond = 0.018f;

        private readonly RandomNumberGenerator random = new();
        private float enemyTimer;
        private bool wasPlaying;

        public override void _Ready()
        {
            if (manager == null || player == null || enemyCatalog == null || enemyCatalog.Enemies.Count == 0 ||
                enemyLimit <= 0 ||
                !float.IsFinite(initialEnemyDelay) || initialEnemyDelay < 0f ||
                !float.IsFinite(baseSpawnInterval) || baseSpawnInterval <= 0f ||
                !float.IsFinite(minimumSpawnInterval) || minimumSpawnInterval <= 0f ||
                minimumSpawnInterval > baseSpawnInterval ||
                !float.IsFinite(spawnAccelerationPerSecond) || spawnAccelerationPerSecond < 0f)
            {
                GD.PushError($"{nameof(SurvivorSpawnDirector)} needs valid references, a non-empty enemy catalog, and valid spawn settings.");
                SetProcess(false);
                return;
            }

            float totalSpawnWeight = 0f;
            foreach (SurvivorEnemyDefinition? enemy in enemyCatalog.Enemies)
            {
                if (enemy == null || enemy.Scene == null ||
                    !float.IsFinite(enemy.SpawnWeight) || enemy.SpawnWeight <= 0f ||
                    !float.IsFinite(enemy.MinimumSpawnDistance) || enemy.MinimumSpawnDistance < 0f ||
                    !float.IsFinite(enemy.MaximumSpawnDistance) ||
                    enemy.MaximumSpawnDistance < enemy.MinimumSpawnDistance ||
                    !float.IsFinite(enemy.MinimumSurvivalTime) || enemy.MinimumSurvivalTime < 0f)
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

            if (IsBreather)
            {
                enemyTimer = Mathf.Max(enemyTimer, 0.2f);
                return;
            }

            enemyTimer -= (float)delta;
            if (enemyTimer <= 0f)
            {
                if (GetTree().GetNodesInGroup(SurvivorGameManager.EnemyGroup).Count < enemyLimit)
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

        public int EncounterNumber => Mathf.FloorToInt(manager.SurvivalTime / EncounterCycleSeconds) + 1;

        public bool IsBreather =>
            manager.SurvivalTime > 0f &&
            manager.SurvivalTime % EncounterCycleSeconds < BreatherDurationSeconds;

        private void BeginRun()
        {
            enemyTimer = initialEnemyDelay;
            wasPlaying = true;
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

        private void Spawn(SurvivorEnemyDefinition enemy)
        {
            Node enemyInstance = enemy.Scene!.Instantiate();
            if (enemyInstance is not Node2D instance || enemyInstance is not ISurvivorDamageable)
            {
                GD.PushError($"{nameof(SurvivorSpawnDirector)} enemy scenes must have a 2D root that implements {nameof(ISurvivorDamageable)}.");
                enemyInstance.Free();
                return;
            }

            float angle = random.RandfRange(0f, Mathf.Tau);
            float distance = random.RandfRange(enemy.MinimumSpawnDistance, enemy.MaximumSpawnDistance);
            instance.AddToGroup(SurvivorGameManager.EnemyGroup);
            instance.AddToGroup(SurvivorGameManager.RunEntityGroup);
            AddChild(instance);
            Vector2 bounds = Vector2.One * (SurvivorArena.WorldExtent - 80f);
            instance.GlobalPosition = (player.GlobalPosition + (Vector2.FromAngle(angle) * distance)).Clamp(-bounds, bounds);
        }
    }
}
