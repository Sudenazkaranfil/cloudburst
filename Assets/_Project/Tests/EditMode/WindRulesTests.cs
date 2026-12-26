using Cloudburst.Gameplay;
using NUnit.Framework;

namespace Cloudburst.Tests
{
    public sealed class WindRulesTests
    {
        [Test]
        public void GetSmoothingFactor_UsesElapsedTimeAndHandlesZeroSettings()
        {
            float smoothing = WindRules.GetSmoothingFactor(0.1f, 0.1f);
            float noElapsedTime = WindRules.GetSmoothingFactor(0.1f, 0f);
            float immediateResponse = WindRules.GetSmoothingFactor(0f, 0.1f);

            Assert.That(smoothing, Is.EqualTo(0.6321f).Within(0.001f));
            Assert.That(noElapsedTime, Is.EqualTo(0f));
            Assert.That(immediateResponse, Is.EqualTo(1f));
        }

        [Test]
        public void GetStrength_ProvidesMinimumForSlowDragAndZeroForStationaryInput()
        {
            float slowDragStrength = WindRules.GetStrength(0.1f, 8f, 0.05f, 2f, 8f);
            float stationaryStrength = WindRules.GetStrength(0f, 8f, 0.05f, 2f, 8f);
            float fastDragStrength = WindRules.GetStrength(20f, 8f, 0.05f, 2f, 8f);

            Assert.That(slowDragStrength, Is.EqualTo(2f));
            Assert.That(stationaryStrength, Is.EqualTo(0f));
            Assert.That(fastDragStrength, Is.EqualTo(8f));
        }
    }
}