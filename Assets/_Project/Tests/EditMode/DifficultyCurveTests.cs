using Cloudburst.Gameplay;
using NUnit.Framework;

namespace Cloudburst.Tests
{
    public sealed class DifficultyCurveTests
    {
        [Test]
        public void EvaluateSpawnInterval_AtSessionStart_ReturnsStartingInterval()
        {
            Assert.That(DifficultyCurve.EvaluateSpawnInterval(0.8f, 0.4f, 0f), Is.EqualTo(0.8f).Within(0.0001f));
        }

        [Test]
        public void EvaluateSpawnInterval_HalfwayThroughSession_ReturnsLinearMidpoint()
        {
            Assert.That(DifficultyCurve.EvaluateSpawnInterval(0.8f, 0.4f, 0.5f), Is.EqualTo(0.6f).Within(0.0001f));
        }

        [Test]
        public void EvaluateSpawnInterval_AfterSessionEnd_ReturnsEndingInterval()
        {
            Assert.That(DifficultyCurve.EvaluateSpawnInterval(0.8f, 0.4f, 1f), Is.EqualTo(0.4f).Within(0.0001f));
        }

        [Test]
        public void EvaluateSinkSpeed_HalfwayThroughSession_ReturnsLinearMidpoint()
        {
            Assert.That(DifficultyCurve.EvaluateSinkSpeed(0.2f, 1f, 0.5f), Is.EqualTo(0.6f).Within(0.0001f));
        }

        [TestCase(0f, 0.2f)]
        [TestCase(1f, 1f)]
        public void EvaluateSinkSpeed_AtSessionBoundaries_ReturnsConfiguredEndpoint(float progress, float expected)
        {
            Assert.That(DifficultyCurve.EvaluateSinkSpeed(0.2f, 1f, progress), Is.EqualTo(expected).Within(0.0001f));
        }

        [TestCase(-1f, 0.8f)]
        [TestCase(2f, 0.4f)]
        public void EvaluateSpawnInterval_ClampsProgress(float progress, float expected)
        {
            Assert.That(DifficultyCurve.EvaluateSpawnInterval(0.8f, 0.4f, progress), Is.EqualTo(expected).Within(0.0001f));
        }
    }
}