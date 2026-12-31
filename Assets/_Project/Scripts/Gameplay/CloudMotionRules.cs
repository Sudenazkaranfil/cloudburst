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

        public static void ApplyScreenBounds(
            float positionX,
            float positionY,
            float velocityX,
            float velocityY,
            float radius,
            float leftEdge,
            float rightEdge,
            float topEdge,
            float bounce,
            out float adjustedPositionX,
            out float adjustedPositionY,
            out float adjustedVelocityX,
            out float adjustedVelocityY)
        {
            float safeRadius = Math.Max(radius, 0f);
            float minimumX = leftEdge + safeRadius;
            float maximumX = rightEdge - safeRadius;
            float bounceAmount = Math.Max(0f, Math.Min(bounce, 1f));

            adjustedPositionX = positionX;
            adjustedPositionY = positionY;
            adjustedVelocityX = velocityX;
            adjustedVelocityY = velocityY;

            if (maximumX < minimumX)
            {
                adjustedPositionX = (leftEdge + rightEdge) * 0.5f;
                adjustedVelocityX = 0f;
            }
            else if (positionX <= minimumX)
            {
                adjustedPositionX = minimumX;
                if (velocityX < 0f)
                {
                    adjustedVelocityX = -velocityX * bounceAmount;
                }
            }
            else if (positionX >= maximumX)
            {
                adjustedPositionX = maximumX;
                if (velocityX > 0f)
                {
                    adjustedVelocityX = -velocityX * bounceAmount;
                }
            }

            float maximumY = topEdge - safeRadius;
            if (positionY >= maximumY)
            {
                adjustedPositionY = maximumY;
                if (velocityY > 0f)
                {
                    adjustedVelocityY = -velocityY * bounceAmount;
                }
            }
        }
    }
}