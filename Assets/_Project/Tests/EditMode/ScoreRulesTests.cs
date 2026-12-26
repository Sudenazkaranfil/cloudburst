using Cloudburst.Gameplay;
using NUnit.Framework;

namespace Cloudburst.Tests
{
    public sealed class ScoreRulesTests
    {
        [Test]
        public void AddMergeScore_TierTwoMerge_AddsOneHundredMetres()
        {
            int altitude = ScoreRules.AddMergeScore(20, 2, false, 100, 250, 300);

            Assert.That(altitude, Is.EqualTo(120));
        }

        [Test]
        public void AddMergeScore_TierThreeMerge_AddsTwoHundredFiftyMetres()
        {
            int altitude = ScoreRules.AddMergeScore(20, 3, false, 100, 250, 300);

            Assert.That(altitude, Is.EqualTo(270));
        }

        [TestCase(4, 1200)]
        [TestCase(5, 1500)]
        public void AddMergeScore_StormMultipliesPointsByResultingTier(int resultingTier, int expectedAltitude)
        {
            int altitude = ScoreRules.AddMergeScore(0, resultingTier, true, 100, 250, 300);

            Assert.That(altitude, Is.EqualTo(expectedAltitude));
        }

        [TestCase(400, 300, 100)]
        [TestCase(200, 300, 0)]
        public void ApplyPenalty_SubtractsPenaltyWithoutGoingBelowZero(int altitude, int penalty, int expectedAltitude)
        {
            int result = ScoreRules.ApplyPenalty(altitude, penalty);

            Assert.That(result, Is.EqualTo(expectedAltitude));
        }

        [Test]
        public void AddMergeScore_NegativeAltitudeIsTreatedAsZero()
        {
            int altitude = ScoreRules.AddMergeScore(-20, 2, false, 100, 250, 300);

            Assert.That(altitude, Is.EqualTo(100));
        }
    }
}