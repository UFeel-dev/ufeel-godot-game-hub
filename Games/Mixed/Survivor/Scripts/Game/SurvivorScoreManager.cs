using System;

namespace GameHub.Survivor
{
    public sealed class SurvivorScoreManager
    {
        private const int PointsPerKill = 10;

        public float SurvivalTime { get; private set; }

        public int EnemiesDefeated { get; private set; }

        public int Score { get; private set; }

        public void BeginRun()
        {
            SurvivalTime = 0f;
            EnemiesDefeated = 0;
            Score = 0;
        }

        public void Tick(float deltaTime)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(deltaTime, 0f);

            SurvivalTime += deltaTime;
        }

        public void RegisterEnemyDefeated(float multiplier)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(multiplier, 1f);
            EnemiesDefeated++;
            Score = checked(Score + (int)MathF.Round(PointsPerKill * multiplier));
        }

        public void Skip(float seconds)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seconds);
            SurvivalTime += seconds;
        }

        public void AddBonus(int points)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(points);
            Score = checked(Score + points);
        }
    }
}
