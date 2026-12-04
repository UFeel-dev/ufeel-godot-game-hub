using System;

namespace GameHub.Survivor
{
    public sealed class SurvivorScoreManager
    {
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

        public void RegisterEnemyDefeated()
        {
            EnemiesDefeated++;
            Score += 10;
        }
    }
}
