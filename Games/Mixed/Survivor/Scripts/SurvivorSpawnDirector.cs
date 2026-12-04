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

            foreach (PackedScene? scene in enemyCatalog.Enemies)
            {
                if (scene == null)
                {
                    GD.PushError($"{nameof(SurvivorEnemyCatalog)} contains an empty enemy scene.");
                    SetProcess(false);
                    return;
                }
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
                    Spawn(enemyCatalog.Enemies[random.RandiRange(0, enemyCatalog.Enemies.Count - 1)], 680f, 900f);

                enemyTimer = Mathf.Max(1f, 3.1f - (manager.SurvivalTime * 0.018f));
            }
        }

        private void BeginRun()
        {
            ClearGroup("SurvivorEnemies");
            enemyTimer = InitialEnemyDelay;
            wasPlaying = true;
        }

        private void Spawn(PackedScene scene, float minDistance, float maxDistance)
        {
            if (scene.Instantiate() is not Node2D instance)
            {
                GD.PushError($"{nameof(SurvivorSpawnDirector)} can only spawn 2D scenes.");
                return;
            }

            float angle = random.RandfRange(0f, Mathf.Tau);
            float distance = random.RandfRange(minDistance, maxDistance);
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
