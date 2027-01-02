using System;

namespace Cloudburst.Gameplay
{
    public static class LightningTargetRules
    {
        public static bool IsInsideSafeArea(
            float viewportX,
            float viewportY,
            float minimumX,
            float maximumX,
            float minimumY,
            float maximumY)
        {
            return minimumX <= maximumX && minimumY <= maximumY &&
                   viewportX >= minimumX && viewportX <= maximumX &&
                   viewportY >= minimumY && viewportY <= maximumY;
        }

        public static bool IsSeparated(
            float firstX,
            float firstY,
            float secondX,
            float secondY,
            float minimumDistance)
        {
            float safeDistance = Math.Max(minimumDistance, 0f);
            float deltaX = firstX - secondX;
            float deltaY = firstY - secondY;
            return deltaX * deltaX + deltaY * deltaY >= safeDistance * safeDistance;
        }

        public static int ToReactionMilliseconds(float reactionSeconds)
        {
            if (float.IsNaN(reactionSeconds) || reactionSeconds <= 0f)
            {
                return 0;
            }

            if (float.IsInfinity(reactionSeconds) || reactionSeconds >= int.MaxValue / 1000f)
            {
                return int.MaxValue;
            }

            return (int)Math.Round(reactionSeconds * 1000d, MidpointRounding.AwayFromZero);
        }

        public static float GetBounceOffset(float elapsedSeconds, float amplitude, float period)
        {
            if (float.IsNaN(elapsedSeconds) || float.IsInfinity(elapsedSeconds) ||
                float.IsNaN(amplitude) || float.IsInfinity(amplitude) || amplitude <= 0f ||
                float.IsNaN(period) || float.IsInfinity(period) || period <= 0f)
            {
                return 0f;
            }

            double angle = elapsedSeconds / period * Math.PI * 2d;
            return (float)(Math.Sin(angle) * amplitude);
        }
    }
}