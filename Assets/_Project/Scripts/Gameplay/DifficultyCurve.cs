using System;

namespace Cloudburst.Gameplay
{
    public static class DifficultyCurve
    {
        public static float EvaluateSpawnInterval(float start, float end, float progress)
        {
            return EvaluateLinear(start, end, progress);
        }

        public static float EvaluateSinkSpeed(float start, float end, float progress)
        {
            return EvaluateLinear(start, end, progress);
        }

        private static float EvaluateLinear(float start, float end, float progress)
        {
            float clampedProgress = Math.Max(0f, Math.Min(progress, 1f));
            return start + (end - start) * clampedProgress;
        }
    }
}