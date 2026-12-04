using System.Collections.Generic;
using Godot;

namespace GameHub.Survivor
{
    public static class SurvivorAreaAttack
    {
        private static readonly List<SurvivorEnemyBase> Hits = new();

        public static void Strike(SurvivorGameManager manager, Vector2 center, float radius, int damage, Color color, bool hurtsEnemies)
        {
            SurvivorBurst.Spawn(center, radius, color, 0.4f);
            if (SurvivorPlayerController.Current is SurvivorPlayerController player &&
                player.GlobalPosition.DistanceSquaredTo(center) <= radius * radius)
            {
                manager.DamagePlayer(damage, center);
            }

            if (!hurtsEnemies)
                return;

            SurvivorTargeting.EnemiesWithin(center, radius, Hits);
            foreach (SurvivorEnemyBase enemy in Hits)
            {
                if (enemy.IsAlive)
                    enemy.TakeDamage(damage * 2, sound: null, origin: center);
            }
        }

        public static void Line(SurvivorGameManager manager, Vector2 from, Vector2 to, float width, int damage, Color color)
        {
            SurvivorBurst.Spawn(to, width * 2f, color, 0.3f);
            if (SurvivorPlayerController.Current is not SurvivorPlayerController player)
                return;

            Vector2 closest = Geometry2D.GetClosestPointToSegment(player.GlobalPosition, from, to);
            if (closest.DistanceSquaredTo(player.GlobalPosition) <= width * width / 4f)
                manager.DamagePlayer(damage, closest);
        }
    }
}
