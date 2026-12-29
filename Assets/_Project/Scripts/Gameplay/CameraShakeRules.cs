using System;

namespace Cloudburst.Gameplay
{
    public static class CameraShakeRules
    {
        public static float AddTrauma(float currentTrauma, float addedTrauma)
        {
            return Math.Min(1f, Math.Max(0f, currentTrauma) + Math.Max(0f, addedTrauma));
        }

        public static float DecayTrauma(float trauma, float decayPerSecond, float deltaTime)
        {
            float safeTrauma = Math.Max(0f, trauma);
            float safeDecay = Math.Max(0f, decayPerSecond);
            float safeDeltaTime = Math.Max(0f, deltaTime);
            return Math.Max(0f, safeTrauma - safeDecay * safeDeltaTime);
        }

        public static float GetShakeMagnitude(float trauma)
        {
            float clampedTrauma = Math.Min(1f, Math.Max(0f, trauma));
            return clampedTrauma * clampedTrauma;
        }
    }
}