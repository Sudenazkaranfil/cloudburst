using System;

namespace Cloudburst.Gameplay
{
    public static class WindRules
    {
        public static float GetSmoothingFactor(float smoothingTime, float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return 0f;
            }

            if (smoothingTime <= 0f)
            {
                return 1f;
            }

            return (float)(1d - Math.Exp(-deltaTime / smoothingTime));
        }

        public static float GetStrength(
            float dragSpeed,
            float maximumInputSpeed,
            float minimumInputSpeed,
            float minimumStrength,
            float maximumStrength)
        {
            if (dragSpeed <= minimumInputSpeed || maximumStrength <= 0f)
            {
                return 0f;
            }

            float normalizedSpeed = Math.Min(Math.Max(dragSpeed / Math.Max(maximumInputSpeed, 0.01f), 0f), 1f);
            float scaledStrength = maximumStrength * normalizedSpeed;
            return Math.Min(maximumStrength, Math.Max(Math.Max(minimumStrength, 0f), scaledStrength));
        }
    }
}