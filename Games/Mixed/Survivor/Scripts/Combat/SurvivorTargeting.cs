using System;
using System.Collections.Generic;
using Godot;

namespace GameHub.Survivor
{
    public static class SurvivorTargeting
    {
        public static SurvivorEnemyBase? FindNearestEnemy(Node2D source)
        {
            ArgumentNullException.ThrowIfNull(source);
            return FindNearestEnemy(source.GlobalPosition, float.PositiveInfinity);
        }

        public static SurvivorEnemyBase? FindNearestEnemy(Vector2 from, float maxDistance, Predicate<SurvivorEnemyBase>? accept = null)
        {
            return SurvivorEnemyRegistry.Current?.FindNearest(from, maxDistance, accept);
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
