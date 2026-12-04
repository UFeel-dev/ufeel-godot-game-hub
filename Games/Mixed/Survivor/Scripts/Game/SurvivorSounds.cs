using GameHub.Common;
using Godot;

namespace GameHub.Survivor
{
    public static class SurvivorSounds
    {
        private const float HitInterval = 0.06f;
        private const float PickupChainWindow = 0.6f;
        private const int PickupChainSteps = 24;

        private static float lastHitTime = float.NegativeInfinity;
        private static float lastPickupTime = float.NegativeInfinity;
        private static int pickupChain;

        public static void Hit(bool critical)
        {
            float now = GameTime.UnscaledTime;
            if (now - lastHitTime < HitInterval && !critical)
                return;

            lastHitTime = now;
            float pitch = critical ? 0.9f : (float)GD.RandRange(1.35, 1.75);
            GameSounds.Play(SoundCue.Hit, critical ? 0.6f : 0.3f, pitch);
        }

        public static void Pickup()
        {
            float now = GameTime.UnscaledTime;
            pickupChain = now - lastPickupTime < PickupChainWindow ? Mathf.Min(pickupChain + 1, PickupChainSteps) : 0;
            lastPickupTime = now;
            GameSounds.Play(SoundCue.MenuMove, 0.8f, Mathf.Pow(2f, pickupChain / 12f));
        }

        public static void Cast(float pitch)
        {
            GameSounds.Play(SoundCue.Shot, 0.6f, pitch);
        }

        public static void Denied()
        {
            GameSounds.Play(SoundCue.MenuBack, 0.5f, 0.7f);
        }

        public static void Fanfare(float pitch = 1f)
        {
            GameSounds.Play(SoundCue.Success, 0.7f, pitch);
        }
    }
}
