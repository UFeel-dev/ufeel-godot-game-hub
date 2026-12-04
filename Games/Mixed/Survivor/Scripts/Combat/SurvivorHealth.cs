using System;
using Godot;

namespace GameHub.Survivor
{
    public partial class SurvivorHealth : Node
    {
        [Export] private int maxHealth = 5;

        [Export(PropertyHint.Range, "0,60,0.1,or_greater")] private float regenerationInterval;

        private int currentMaxHealth;
        private float regenerationTimer;

        public int CurrentHealth { get; private set; }

        public int MaxHealth => currentMaxHealth;

        public event Action? Depleted;

        public override void _Ready()
        {
            if (maxHealth <= 0 || !SurvivorValidation.IsNonNegative(regenerationInterval))
            {
                GD.PushError($"{Name} must have a positive maximum health and a non-negative regeneration interval.");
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
            regenerationTimer = 0f;
        }

        public int TakeDamage(int amount)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

            if (CurrentHealth == 0)
                return 0;

            int damageDealt = Math.Min(CurrentHealth, amount);
            CurrentHealth -= damageDealt;
            if (CurrentHealth == 0)
                Depleted?.Invoke();

            return damageDealt;
        }

        public void Heal(int amount)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

            if (CurrentHealth > 0)
                CurrentHealth = (int)Math.Min(currentMaxHealth, (long)CurrentHealth + amount);
        }

        public void Regenerate(float deltaTime)
        {
            if (regenerationInterval <= 0f || CurrentHealth == 0 || CurrentHealth >= currentMaxHealth)
            {
                regenerationTimer = 0f;
                return;
            }

            regenerationTimer += deltaTime;
            if (regenerationTimer < regenerationInterval)
                return;

            regenerationTimer -= regenerationInterval;
            Heal(1);
        }

        public void Revive(int amount)
        {
            CurrentHealth = Math.Clamp(amount, 1, currentMaxHealth);
        }

        public void ScaleMaximum(float multiplier)
        {
            currentMaxHealth = Math.Max(1, (int)MathF.Round(maxHealth * multiplier));
            CurrentHealth = currentMaxHealth;
        }

        public void IncreaseMaxHealth(int amount)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

            currentMaxHealth = checked(currentMaxHealth + amount);
            CurrentHealth = checked(CurrentHealth + amount);
        }
    }
}
