using System.Collections.Generic;
using System.Linq;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorSpawnDirector : Node2D
    {
        private const float BreakDelay = 0.2f;
        private const float ArenaMargin = 80f;
        private const float LineSpacing = 48f;
        private const float ClusterRadius = 90f;
        private const float SurroundArc = 1.75f;
        private const float PackSpread = 40f;
        private const float MixedEliteChance = 0.03f;
        private const float BossDistance = 520f;
        private const float BossSpawnSlowdown = 2.5f;
        private const float BossEnemyShare = 0.5f;

        [Export] private SurvivorGameManager manager = null!;
        [Export] private SurvivorPlayerController player = null!;
        [Export] private SurvivorEnemyCatalog enemyCatalog = null!;

        private readonly RandomNumberGenerator random = new();
        private readonly List<SurvivorScriptedSpawn> scripted = new();
        private int nextScripted;
        private float enemyTimer;
        private bool wasPlaying;

        public bool SpawningEnabled { get; set; } = true;

        public int? EnemyLimitOverride { get; set; }

        public int EnemyLimit => EnemyLimitOverride ??
            Mathf.RoundToInt((manager.Stage.SegmentAt(manager.SurvivalTime)?.EnemyLimit ?? 0) * (manager.IsBossFight ? BossEnemyShare : 1f));

        public IReadOnlyList<SurvivorEnemyDefinition> EnemyTypes => enemyCatalog.Enemies;

        public IReadOnlyList<SurvivorEnemyDefinition> SummonedTypes => enemyCatalog.Summoned;

        private static int LivingEnemies => SurvivorEnemyRegistry.Current?.Count ?? 0;

        public override void _Ready()
        {
            if (manager == null || player == null || enemyCatalog == null || enemyCatalog.Enemies.Count == 0)
            {
                GD.PushError($"{nameof(SurvivorSpawnDirector)} needs its manager, player and a non-empty enemy catalog.");
                SetProcess(false);
                return;
            }

            foreach (SurvivorEnemyDefinition? enemy in enemyCatalog.Enemies)
            {
                string? error = enemy == null ? "an empty entry" : enemy.ValidationError();
                if (error != null)
                {
                    GD.PushError($"{nameof(SurvivorEnemyCatalog)} has {error}.");
                    SetProcess(false);
                    return;
                }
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

            float time = manager.SurvivalTime;
            SpawnScripted(time);
            if (!SpawningEnabled || SurvivorWaves.IsBreak(time))
            {
                enemyTimer = Mathf.Max(enemyTimer, BreakDelay);
                return;
            }

            enemyTimer -= (float)delta;
            if (enemyTimer > 0f)
                return;

            SurvivorWaveSegment? segment = manager.Stage.SegmentAt(time);
            if (segment == null)
                return;

            int room = EnemyLimit - LivingEnemies;
            int groups = Mathf.Min(room, segment.GroupSize(time));
            for (int i = 0; i < groups && room > 0; i++)
            {
                SurvivorEnemyDefinition? enemy = Choose(segment.Enemies);
                if (enemy == null)
                    continue;

                if (random.Randf() < segment.EliteChance)
                {
                    SpawnElite(enemy, null);
                    room--;
                }
                else
                {
                    room -= SpawnPack(enemy, room);
                }
            }

            enemyTimer = segment.SpawnInterval(time) * (manager.IsBossFight ? BossSpawnSlowdown : 1f);
        }

        public void SpawnNow(SurvivorEnemyDefinition enemy, int count)
        {
            for (int i = 0; i < count; i++)
                SpawnPack(enemy, int.MaxValue);
        }

        public void SpawnMixed(int count)
        {
            for (int i = 0; i < count; i++)
            {
                SurvivorEnemyDefinition? enemy = Choose(enemyCatalog.Enemies);
                if (enemy != null)
                    Spawn(enemy, null, random.Randf() < MixedEliteChance ? SurvivorElites.Random() : null);
            }
        }

        public SurvivorEnemyBase? SpawnBoss(SurvivorEnemyDefinition boss)
        {
            return Spawn(boss, player.GlobalPosition + (Vector2.FromAngle(random.RandfRange(0f, Mathf.Tau)) * BossDistance), scaling: manager.Stage.BossScalingAt(manager.SurvivalTime));
        }

        public void SpawnElite(SurvivorEnemyDefinition enemy, SurvivorEliteModifier? modifier)
        {
            SurvivorEliteModifier elite = modifier ?? SurvivorElites.Random();
            if (Spawn(enemy, null, elite) != null)
                manager.AnnounceElite(enemy, elite);
        }

        public void SpawnPattern(SurvivorEnemyDefinition enemy, int count, SurvivorSpawnPattern pattern, float distance, bool elite = false)
        {
            Vector2 center = player.GlobalPosition;
            float axis = random.RandfRange(0f, Mathf.Tau);
            Vector2 direction = Vector2.FromAngle(axis);
            for (int i = 0; i < count; i++)
            {
                float share = count == 1 ? 0.5f : (float)i / (count - 1);
                Vector2 position = pattern switch
                {
                    SurvivorSpawnPattern.Ring => center + (Vector2.FromAngle(axis + (Mathf.Tau * i / count)) * distance),
                    SurvivorSpawnPattern.Line => center + (direction * distance) + (direction.Orthogonal() * (i - ((count - 1) / 2f)) * LineSpacing),
                    SurvivorSpawnPattern.Cluster => center + (direction * distance) + (Vector2.FromAngle(random.RandfRange(0f, Mathf.Tau)) * random.RandfRange(0f, ClusterRadius)),
                    _ => center + (Vector2.FromAngle(axis + (i % 2 == 0 ? 0f : Mathf.Pi) + ((share - 0.5f) * SurroundArc)) * distance),
                };
                SurvivorEliteModifier? modifier = elite ? SurvivorElites.Random() : null;
                if (Spawn(enemy, position, modifier) != null && modifier is SurvivorEliteModifier announced && i == 0)
                    manager.AnnounceElite(enemy, announced);
            }
        }

        public void SpawnAtDeferred(SurvivorEnemyDefinition enemy, Vector2 position, Vector2 launchTo)
        {
            Callable.From(() =>
            {
                if (manager.IsRunInProgress)
                    Spawn(enemy, position)?.LaunchToward(launchTo);
            }).CallDeferred();
        }

        public bool TrySpawnMinion(SurvivorEnemyDefinition enemy, Vector2 position)
        {
            return LivingEnemies < EnemyLimit && Spawn(enemy, position) != null;
        }

        private void BeginRun()
        {
            enemyTimer = manager.Stage.FirstSpawnSeconds;
            wasPlaying = true;
            SpawningEnabled = true;
            scripted.Clear();
            scripted.AddRange(manager.Stage.ScriptedSpawns.OrderBy(spawn => spawn.TimeSeconds));
            nextScripted = 0;
        }

        private void SpawnScripted(float time)
        {
            while (nextScripted < scripted.Count && scripted[nextScripted].TimeSeconds <= time)
            {
                SurvivorScriptedSpawn spawn = scripted[nextScripted++];
                if (SpawningEnabled)
                    SpawnPattern(spawn.Enemy!, spawn.Count, spawn.Pattern, spawn.Distance, spawn.Elite);
            }
        }

        private int SpawnPack(SurvivorEnemyDefinition enemy, int room)
        {
            int count = Mathf.Min(room, enemy.PackSize);
            Vector2 center = player.GlobalPosition +
                (Vector2.FromAngle(random.RandfRange(0f, Mathf.Tau)) * random.RandfRange(enemy.MinimumSpawnDistance, enemy.MaximumSpawnDistance));
            for (int i = 0; i < count; i++)
            {
                Vector2 offset = count == 1 ? Vector2.Zero : Vector2.FromAngle(random.RandfRange(0f, Mathf.Tau)) * random.RandfRange(0f, PackSpread);
                Spawn(enemy, center + offset);
            }

            return count;
        }

        private SurvivorEnemyDefinition? Choose(Godot.Collections.Array<SurvivorEnemyDefinition> enemies)
        {
            float totalWeight = 0f;
            foreach (SurvivorEnemyDefinition enemy in enemies)
                totalWeight += enemy.SpawnWeight;

            float choice = random.RandfRange(0f, totalWeight);
            foreach (SurvivorEnemyDefinition enemy in enemies)
            {
                choice -= enemy.SpawnWeight;
                if (choice <= 0f)
                    return enemy;
            }

            return enemies.Count > 0 ? enemies[^1] : null;
        }

        private SurvivorEnemyBase? Spawn(SurvivorEnemyDefinition enemy, Vector2? position, SurvivorEliteModifier? elite = null, SurvivorEnemyScaling? scaling = null)
        {
            Node enemyInstance = enemy.Scene!.Instantiate();
            if (enemyInstance is not SurvivorEnemyBase instance)
            {
                GD.PushError($"{nameof(SurvivorSpawnDirector)} enemy scenes must have a {nameof(SurvivorEnemyBase)} root.");
                enemyInstance.Free();
                return null;
            }

            Vector2 target = position ??
                player.GlobalPosition + (Vector2.FromAngle(random.RandfRange(0f, Mathf.Tau)) * random.RandfRange(enemy.MinimumSpawnDistance, enemy.MaximumSpawnDistance));
            instance.AddToGroup(SurvivorGameManager.EnemyGroup);
            instance.AddToGroup(SurvivorGameManager.RunEntityGroup);
            AddChild(instance);
            instance.GlobalPosition = SurvivorArena.ClampInside(target, ArenaMargin);
            instance.Configure(enemy, scaling ?? manager.Stage.ScalingAt(manager.SurvivalTime), elite);
            manager.AnnounceEnemy(enemy);
            return instance;
        }
    }
}
