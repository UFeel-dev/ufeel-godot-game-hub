using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public static class SurvivorSounds
    {
        private const float PickupChainWindow = 0.6f;
        private const int PickupChainSteps = 24;

        private static float lastPickupTime = float.NegativeInfinity;
        private static int pickupChain;

        public static void Play(SurvivorSound sound, float volume = 1f, float pitch = 1f)
        {
            SurvivorAudio.Current?.Play(sound, null, volume, pitch);
        }

        public static void PlayAt(SurvivorSound sound, Vector2 position, float volume = 1f, float pitch = 1f)
        {
            SurvivorAudio.Current?.Play(sound, position, volume, pitch);
        }

        public static void Hit(bool critical)
        {
            Play(critical ? SurvivorSound.EnemyCritical : SurvivorSound.EnemyHit);
        }

        public static void Pickup()
        {
            float now = GameTime.UnscaledTime;
            pickupChain = now - lastPickupTime < PickupChainWindow ? Mathf.Min(pickupChain + 1, PickupChainSteps) : 0;
            lastPickupTime = now;
            Play(SurvivorSound.Pickup, 1f, Mathf.Pow(2f, pickupChain / 24f));
        }

        public static void Cast(float pitch)
        {
            Play(SurvivorSound.CastArcane, 1f, pitch);
        }

        public static void Denied()
        {
            Play(SurvivorSound.Denied);
        }

        public static void Fanfare(float pitch = 1f)
        {
            Play(SurvivorSound.WaveEvent, 1f, pitch);
        }
    }
}
