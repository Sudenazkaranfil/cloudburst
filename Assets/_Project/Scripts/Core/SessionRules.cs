using System;

namespace Cloudburst.Core
{
    public static class SessionRules
    {
        public static float AdvanceTime(float timeRemaining, float elapsedTime)
        {
            float safeTimeRemaining = Math.Max(timeRemaining, 0f);
            float safeElapsedTime = Math.Max(elapsedTime, 0f);
            return Math.Max(safeTimeRemaining - safeElapsedTime, 0f);
        }

        public static float GetProgress(float sessionDuration, float timeRemaining)
        {
            if (sessionDuration <= 0f)
            {
                return 1f;
            }

            float clampedTimeRemaining = Math.Max(0f, Math.Min(timeRemaining, sessionDuration));
            return 1f - clampedTimeRemaining / sessionDuration;
        }
    }
}