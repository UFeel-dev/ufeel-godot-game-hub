using System;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorHealth : Node
    {
        [Export] private int maxHealth = 5;

        private int currentMaxHealth;

        public int CurrentHealth { get; private set; }

        public int MaxHealth => currentMaxHealth;

        public event Action? Depleted;

        public override void _Ready()
        {
            if (maxHealth <= 0)
            {
                GD.PushError($"{Name} must have a positive maximum health.");
                return;
            }

            currentMaxHealth = maxHealth;
            CurrentHealth = currentMaxHealth;
        }

        public void Reset()
        {
            if (maxHealth <= 0)
                throw new InvalidOperationException($"{Name} must have a positive maximum health.");

            currentMaxHealth = maxHealth;
            CurrentHealth = currentMaxHealth;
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
                CurrentHealth = (int)Math.Min(currentMaxHealth, (long)CurrentHealth + amount);
        }

        public void IncreaseMaxHealth(int amount)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

            currentMaxHealth = checked(currentMaxHealth + amount);
            CurrentHealth = checked(CurrentHealth + amount);
        }
    }
}
