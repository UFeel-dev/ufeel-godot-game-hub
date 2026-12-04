using System;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorHealth : Node
    {
        [Export] private int maxHealth = 5;

        public int CurrentHealth { get; private set; }

        public int MaxHealth => maxHealth;

        public event Action? Depleted;

        public override void _Ready()
        {
            if (maxHealth <= 0)
            {
                GD.PushError($"{Name} must have a positive maximum health.");
                return;
            }

            CurrentHealth = maxHealth;
        }

        public void Reset()
        {
            if (maxHealth <= 0)
                throw new InvalidOperationException($"{Name} must have a positive maximum health.");

            CurrentHealth = maxHealth;
        }

        public void TakeDamage(int amount)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

            if (CurrentHealth == 0)
                return;

            CurrentHealth = Math.Max(0, CurrentHealth - amount);
            if (CurrentHealth == 0)
                Depleted?.Invoke();
        }

        public void Heal(int amount)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

            if (CurrentHealth > 0)
                CurrentHealth = (int)Math.Min(maxHealth, (long)CurrentHealth + amount);
        }
    }
}
