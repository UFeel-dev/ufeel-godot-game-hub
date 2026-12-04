using System.Collections.Generic;
using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorChainLightningHitEffect : SurvivorHitEffect
    {
        [Export(PropertyHint.Range, "1,10,1,or_greater")] private int jumps = 3;
        [Export(PropertyHint.Range, "1,1000,1,or_greater")] private float jumpRange = 180f;
        [Export(PropertyHint.Range, "1,100,1,or_greater")] private int damage = 1;
        [Export] private Color arcColor = new(0.55f, 0.82f, 1f, 1f);

        public override string? ValidationError()
        {
            return jumps > 0 && SurvivorValidation.IsPositive(jumpRange) && damage > 0
                ? null
                : "chain lightning needs positive jumps, jump range, and damage";
        }

        public override void Apply(SurvivorHitInfo hit)
        {
            HashSet<SurvivorEnemyBase> struck = new() { hit.Target };
            List<Vector2> arcPoints = new() { hit.Target.GlobalPosition };
            SurvivorEnemyBase current = hit.Target;
            for (int i = 0; i < jumps; i++)
            {
                SurvivorEnemyBase? next = SurvivorTargeting.FindNearestEnemy(
                    current.GlobalPosition,
                    jumpRange,
                    enemy => !struck.Contains(enemy));
                if (next == null)
                    break;

                struck.Add(next);
                arcPoints.Add(next.GlobalPosition);
                next.TakeDamage(hit.Context.ScaleDamage(damage), sound: SurvivorSound.Zap, source: hit.Context.SpellId);
                current = next;
            }

            if (arcPoints.Count > 1)
                SurvivorBeam.Spawn(hit.Context, arcPoints, arcColor, jagged: true);
        }
    }
}
