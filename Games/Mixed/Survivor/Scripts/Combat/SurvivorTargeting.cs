using System;
using Godot;

namespace GameHub.Survivor
{
    public static class SurvivorTargeting
    {
        public static Node2D? FindNearestEnemy(Node2D source)
        {
            ArgumentNullException.ThrowIfNull(source);
            float nearestDistanceSquared = float.PositiveInfinity;
            Node2D? nearest = null;

            foreach (Node candidate in source.GetTree().GetNodesInGroup(SurvivorGameManager.EnemyGroup))
            {
                if (!GodotObject.IsInstanceValid(candidate) ||
                    candidate is not Node2D target ||
                    candidate is not ISurvivorDamageable)
                {
                    continue;
                }

                float distanceSquared = source.GlobalPosition.DistanceSquaredTo(target.GlobalPosition);
                if (distanceSquared <= 0f || distanceSquared >= nearestDistanceSquared)
                    continue;

                nearestDistanceSquared = distanceSquared;
                nearest = target;
            }

            return nearest;
        }
    }
}
