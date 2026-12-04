using System;
using System.Collections.Generic;
using Godot;

namespace GameHub.Survivor
{
    public static class SurvivorTargeting
    {
        public static readonly Predicate<SurvivorEnemyBase> IsClearHeaded = enemy => !enemy.IsConfused;

        public static SurvivorEnemyBase? FindNearestEnemy(Node2D source)
        {
            ArgumentNullException.ThrowIfNull(source);
            return FindNearestEnemy(source.GlobalPosition, float.PositiveInfinity);
        }

        public static SurvivorEnemyBase? FindNearestEnemy(Vector2 from, float maxDistance, Predicate<SurvivorEnemyBase>? accept = null)
        {
            return SurvivorEnemyRegistry.Current?.FindNearest(from, maxDistance, accept);
        }

        public static SurvivorEnemyBase? FindNearestThreat(Vector2 from, float maxDistance)
        {
            return FindNearestEnemy(from, maxDistance, IsClearHeaded) ?? FindNearestEnemy(from, maxDistance);
        }

        public static void EnemiesWithin(Vector2 center, float radius, List<SurvivorEnemyBase> results)
        {
            if (SurvivorEnemyRegistry.Current is SurvivorEnemyRegistry registry)
                registry.QueryRadius(center, radius, results);
            else
                results.Clear();
        }
    }
}
