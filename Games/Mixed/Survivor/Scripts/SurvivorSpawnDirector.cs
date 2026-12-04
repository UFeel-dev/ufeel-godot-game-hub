using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorSpawnDirector : Node2D
    {
        private const int EnemyLimit = 16;
        private const float InitialEnemyDelay = 0.7f;

        [Export] private SurvivorGameManager manager = null!;
        [Export] private SurvivorPlayerController player = null!;
        [Export] private SurvivorEnemyCatalog enemyCatalog = null!;

        private readonly RandomNumberGenerator random = new();
        private float enemyTimer;
        private bool wasPlaying;

        public override void _Ready()
        {
            if (manager == null || player == null || enemyCatalog == null || enemyCatalog.Enemies.Count == 0)
            {
                GD.PushError($"{nameof(SurvivorSpawnDirector)} needs a manager, player, and non-empty enemy catalog.");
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
                    enemy.MaximumSpawnDistance < enemy.MinimumSpawnDistance)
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
            if (!manager.IsPlaying)
            {
                wasPlaying = false;
                return;
            }

            if (!wasPlaying)
                BeginRun();

            enemyTimer -= (float)delta;
            if (enemyTimer <= 0f)
            {
                if (GetTree().GetNodesInGroup("SurvivorEnemies").Count < EnemyLimit)
                    Spawn(ChooseEnemy());

                enemyTimer = Mathf.Max(1f, 3.1f - (manager.SurvivalTime * 0.018f));
            }
        }

        private void BeginRun()
        {
            ClearGroup("SurvivorEnemies");
            enemyTimer = InitialEnemyDelay;
            wasPlaying = true;
        }

        private SurvivorEnemyDefinition ChooseEnemy()
        {
            float totalWeight = 0f;
            foreach (SurvivorEnemyDefinition enemy in enemyCatalog.Enemies)
                totalWeight += enemy.SpawnWeight;

            float choice = random.RandfRange(0f, totalWeight);
            foreach (SurvivorEnemyDefinition enemy in enemyCatalog.Enemies)
            {
                choice -= enemy.SpawnWeight;
                if (choice <= 0f)
                    return enemy;
            }

            return enemyCatalog.Enemies[^1];
        }

        private void Spawn(SurvivorEnemyDefinition enemy)
        {
            Node enemyInstance = enemy.Scene!.Instantiate();
            if (enemyInstance is not Node2D instance)
            {
                GD.PushError($"{nameof(SurvivorSpawnDirector)} can only spawn 2D scenes.");
                enemyInstance.Free();
                return;
            }

            float angle = random.RandfRange(0f, Mathf.Tau);
            float distance = random.RandfRange(enemy.MinimumSpawnDistance, enemy.MaximumSpawnDistance);
            AddChild(instance);
            Vector2 bounds = Vector2.One * (SurvivorArena.WorldExtent - 80f);
            instance.GlobalPosition = (player.GlobalPosition + (Vector2.FromAngle(angle) * distance)).Clamp(-bounds, bounds);
        }

        private void ClearGroup(string group)
        {
            foreach (Node node in GetTree().GetNodesInGroup(group))
            {
                node.QueueFree();
            }
        }
    }
}
