using Cloudburst.Gameplay;
using NUnit.Framework;

namespace Cloudburst.Tests
{
    public sealed class CloudMotionRulesTests
    {
        [TestCase(0f, 0.5f, 0.5f, -0.25f)]
        [TestCase(-0.5f, 0.5f, 0.5f, 0f)]
        [TestCase(-2f, 0.5f, 0.5f, 0.75f)]
        public void GetSinkAcceleration_ApproachesTargetSinkVelocity(
            float verticalVelocity,
            float sinkSpeed,
            float response,
            float expectedAcceleration)
        {
            float acceleration = CloudMotionRules.GetSinkAcceleration(verticalVelocity, sinkSpeed, response);

            Assert.That(acceleration, Is.EqualTo(expectedAcceleration).Within(0.0001f));
        }

        [Test]
        public void GetSpeedClampMultiplier_OnlyReducesVelocityAboveMaximum()
        {
            float belowMaximum = CloudMotionRules.GetSpeedClampMultiplier(3f, 5f);
            float aboveMaximum = CloudMotionRules.GetSpeedClampMultiplier(10f, 5f);

            Assert.That(belowMaximum, Is.EqualTo(1f));
            Assert.That(aboveMaximum, Is.EqualTo(0.5f));
        }

        [Test]
        public void ApplyScreenBounds_BouncesFromLeftEdge()
        {
            AssertScreenBounds(-6f, 2f, -4f, -1f, 1f, -5f, 5f, 10f, 0.5f, -4f, 2f, 2f, -1f);
        }

        [Test]
        public void ApplyScreenBounds_BouncesFromRightEdge()
        {
            AssertScreenBounds(6f, 2f, 4f, -1f, 1f, -5f, 5f, 10f, 0.5f, 4f, 2f, -2f, -1f);
        }

        [Test]
        public void ApplyScreenBounds_BouncesFromTopEdge()
        {
            AssertScreenBounds(0f, 10f, 2f, 4f, 1f, -5f, 5f, 10f, 0.5f, 0f, 9f, 2f, -2f);
        }

        [Test]
        public void ApplyScreenBounds_LeavesCloudInsideBoundsUnchanged()
        {
            AssertScreenBounds(0f, 0f, 2f, -2f, 1f, -5f, 5f, 10f, 0.5f, 0f, 0f, 2f, -2f);
        }

        [Test]
        public void ApplyScreenBounds_LeavesInwardMotionAndUnboundedBottomAlone()
        {
            AssertScreenBounds(-4f, -20f, 2f, -3f, 1f, -5f, 5f, 10f, 0.5f, -4f, -20f, 2f, -3f);
        }

        [Test]
        public void ApplyScreenBounds_HandlesCornerAndCloudRadius()
        {
            AssertScreenBounds(9f, 9f, 4f, 2f, 2f, -10f, 10f, 10f, 0.5f, 8f, 8f, -2f, -1f);
        }

        [Test]
        public void ApplyScreenBounds_CentersCloudWhenViewportIsTooNarrow()
        {
            AssertScreenBounds(0.5f, 2f, -4f, 1f, 2f, -1f, 1f, 10f, 0.5f, 0f, 2f, 0f, 1f);
        }

        private static void AssertScreenBounds(
            float positionX,
            float positionY,
            float velocityX,
            float velocityY,
            float radius,
            float leftEdge,
            float rightEdge,
            float topEdge,
            float bounce,
            float expectedPositionX,
            float expectedPositionY,
            float expectedVelocityX,
            float expectedVelocityY)
        {
            CloudMotionRules.ApplyScreenBounds(
                positionX,
                positionY,
                velocityX,
                velocityY,
                radius,
                leftEdge,
                rightEdge,
                topEdge,
                bounce,
                out float adjustedPositionX,
                out float adjustedPositionY,
                out float adjustedVelocityX,
                out float adjustedVelocityY);

            Assert.That(adjustedPositionX, Is.EqualTo(expectedPositionX).Within(0.0001f));
            Assert.That(adjustedPositionY, Is.EqualTo(expectedPositionY).Within(0.0001f));
            Assert.That(adjustedVelocityX, Is.EqualTo(expectedVelocityX).Within(0.0001f));
            Assert.That(adjustedVelocityY, Is.EqualTo(expectedVelocityY).Within(0.0001f));
        }
    }
}