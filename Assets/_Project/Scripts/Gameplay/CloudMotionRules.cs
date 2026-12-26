using System;

namespace Cloudburst.Gameplay
{
    public static class CloudMotionRules
    {
        public static float GetSinkAcceleration(float verticalVelocity, float sinkSpeed, float response)
        {
            float targetVerticalVelocity = -Math.Max(sinkSpeed, 0f);
            return (targetVerticalVelocity - verticalVelocity) * Math.Max(response, 0f);
        }

        public static float GetSpeedClampMultiplier(float speed, float maximumSpeed)
        {
            if (float.IsNaN(speed) || speed <= maximumSpeed || speed <= 0f || maximumSpeed <= 0f)
            {
                return 1f;
            }

            return maximumSpeed / speed;
        }
    }
}