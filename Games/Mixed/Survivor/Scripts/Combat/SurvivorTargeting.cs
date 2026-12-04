using System;
using Godot;

namespace GameHub.Survivor
{
    public static class SurvivorTargeting
    {
        public static SurvivorEnemyBase? FindNearestEnemy(Node2D source)
        {
            ArgumentNullException.ThrowIfNull(source);
            return FindNearestEnemy(source.GetTree(), source.GlobalPosition, float.PositiveInfinity);
        }

        public static SurvivorEnemyBase? FindNearestEnemy(
            SceneTree tree,
            Vector2 from,
            float maxDistance,
            Predicate<SurvivorEnemyBase>? accept = null)
        {
            SurvivorEnemyBase? nearest = null;
            float nearestDistanceSquared = maxDistance * maxDistance;
            foreach (Node node in tree.GetNodesInGroup(SurvivorGameManager.EnemyGroup))
            {
                if (node is not SurvivorEnemyBase enemy || !enemy.IsAlive || (accept != null && !accept(enemy)))
                    continue;

                float distanceSquared = from.DistanceSquaredTo(enemy.GlobalPosition);
                if (distanceSquared > nearestDistanceSquared)
                    continue;

                nearest = enemy;
                nearestDistanceSquared = distanceSquared;
            }

            return nearest;
        }
    }
}
