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
    }
}