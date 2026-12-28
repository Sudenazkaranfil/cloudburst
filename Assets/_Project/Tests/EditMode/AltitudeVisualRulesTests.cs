using Cloudburst.Gameplay;
using NUnit.Framework;

namespace Cloudburst.Tests
{
    public sealed class AltitudeVisualRulesTests
    {
        [TestCase(0, AltitudeZone.Troposphere)]
        [TestCase(999, AltitudeZone.Troposphere)]
        [TestCase(1000, AltitudeZone.Stratosphere)]
        [TestCase(4999, AltitudeZone.Stratosphere)]
        [TestCase(5000, AltitudeZone.NearSpace)]
        public void GetZone_UsesConfiguredBoundaries(int altitude, AltitudeZone expectedZone)
        {
            AltitudeZone zone = AltitudeVisualRules.GetZone(altitude, 1000, 5000);

            Assert.That(zone, Is.EqualTo(expectedZone));
        }

        [Test]
        public void GetZone_AscendingAndDescendingAltitudeUsesCurrentValue()
        {
            AltitudeZone ascendingZone = AltitudeVisualRules.GetZone(3200, 1000, 5000);
            AltitudeZone descendingZone = AltitudeVisualRules.GetZone(800, 1000, 5000);

            Assert.That(ascendingZone, Is.EqualTo(AltitudeZone.Stratosphere));
            Assert.That(descendingZone, Is.EqualTo(AltitudeZone.Troposphere));
        }

        [TestCase(-100, 5000, 0f)]
        [TestCase(2500, 5000, 0.5f)]
        [TestCase(6000, 5000, 1f)]
        public void GetSkyProgress_ClampsAndInterpolates(int altitude, int nearSpaceAltitude, float expectedProgress)
        {
            float progress = AltitudeVisualRules.GetSkyProgress(altitude, nearSpaceAltitude);

            Assert.That(progress, Is.EqualTo(expectedProgress).Within(0.0001f));
        }

        [TestCase(3999, 5000, 1000, 0f)]
        [TestCase(5500, 5000, 1000, 0.5f)]
        [TestCase(7000, 5000, 1000, 1f)]
        public void GetStarFadeProgress_FadesInAfterNearSpaceAndClamps(
            int altitude,
            int nearSpaceAltitude,
            int fadeInRange,
            float expectedProgress)
        {
            float progress = AltitudeVisualRules.GetStarFadeProgress(altitude, nearSpaceAltitude, fadeInRange);

            Assert.That(progress, Is.EqualTo(expectedProgress).Within(0.0001f));
        }

        [TestCase(AltitudeZone.Troposphere, "TROPOSPHERE")]
        [TestCase(AltitudeZone.Stratosphere, "STRATOSPHERE")]
        [TestCase(AltitudeZone.NearSpace, "NEAR SPACE")]
        public void GetZoneLabel_UsesHudNames(AltitudeZone zone, string expectedLabel)
        {
            Assert.That(AltitudeVisualRules.GetZoneLabel(zone), Is.EqualTo(expectedLabel));
        }
    }
}