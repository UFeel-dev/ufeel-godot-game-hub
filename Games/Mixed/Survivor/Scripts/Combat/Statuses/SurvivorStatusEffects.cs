using System.Collections.Generic;
using Godot;

namespace GameHub.Survivor
{
    public sealed class SurvivorStatusEffects
    {
        private readonly List<ActiveStatus> active = new();

        public float MoveSpeedMultiplier
        {
            get
            {
                float multiplier = 1f;
                foreach (ActiveStatus status in active)
                    multiplier *= status.Status.MoveSpeedMultiplier;

                return multiplier;
            }
        }

        public float DamageTakenMultiplier
        {
            get
            {
                float multiplier = 1f;
                foreach (ActiveStatus status in active)
                    multiplier *= status.Status.DamageTakenMultiplier;

                return multiplier;
            }
        }

        public int ArmorReduction
        {
            get
            {
                int reduction = 0;
                foreach (ActiveStatus status in active)
                    reduction += status.Status.ArmorReduction;

                return reduction;
            }
        }

        public bool BlocksRegeneration => active.Exists(status => status.Status.BlocksRegeneration);

        public bool BlocksAttacks => active.Exists(status => status.Status.BlocksAttacks);

        /// <summary>Gets the forced target. Targeting the player wins over targeting other enemies.</summary>
        public SurvivorEnemyTarget? TargetOverride
        {
            get
            {
                SurvivorEnemyTarget? target = null;
                foreach (ActiveStatus status in active)
                {
                    SurvivorEnemyTarget? statusTarget = status.Status.TargetOverride;
                    if (statusTarget == SurvivorEnemyTarget.Player)
                        return statusTarget;

                    target ??= statusTarget;
                }

                return target;
            }
        }

        public Color? Tint => active.Count == 0 ? null : active[^1].Status.Tint;

        public void Apply(SurvivorStatus status)
        {
            ActiveStatus? current = active.Find(candidate => candidate.Status == status);
            if (current == null)
            {
                active.Add(new ActiveStatus(status));
                return;
            }

            current.Remaining = Mathf.Max(current.Remaining, status.Duration);
        }

        public void Tick(SurvivorEnemyBase target, float deltaTime)
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                ActiveStatus status = active[i];
                if (status.Status.TickInterval > 0f)
                {
                    status.TickTimer -= deltaTime;
                    if (status.TickTimer <= 0f)
                    {
                        status.TickTimer += status.Status.TickInterval;
                        status.Status.OnTick(target);
                    }
                }

                status.Remaining -= deltaTime;
                if (status.Remaining <= 0f)
                    active.RemoveAt(i);
            }
        }

        private sealed class ActiveStatus
        {
            public ActiveStatus(SurvivorStatus status)
            {
                Status = status;
                Remaining = status.Duration;
                TickTimer = status.TickInterval;
            }

            public SurvivorStatus Status { get; }

            public float Remaining { get; set; }

            public float TickTimer { get; set; }
        }
    }
}
