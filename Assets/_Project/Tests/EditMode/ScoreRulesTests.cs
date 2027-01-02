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

        [TestCase(600, 1, 150, 450)]
        [TestCase(600, 3, 150, 150)]
        [TestCase(200, 2, 150, 0)]
        public void ApplyFlightLinePenalty_SubtractsPenaltyPerTierWithoutGoingBelowZero(
            int altitude,
            int tier,
            int penaltyPerTier,
            int expectedAltitude)
        {
            int result = ScoreRules.ApplyFlightLinePenalty(altitude, tier, penaltyPerTier);

            Assert.That(result, Is.EqualTo(expectedAltitude));
        }

        [Test]
        public void ApplyFlightLinePenalty_ClampsNegativeInputsAndLargePenalty()
        {
            int result = ScoreRules.ApplyFlightLinePenalty(int.MaxValue, int.MaxValue, int.MaxValue);

            Assert.That(result, Is.Zero);
            Assert.That(ScoreRules.ApplyFlightLinePenalty(-10, -1, 150), Is.Zero);
            Assert.That(ScoreRules.ApplyFlightLinePenalty(200, -1, 150), Is.EqualTo(200));
            Assert.That(ScoreRules.ApplyFlightLinePenalty(200, 2, -150), Is.EqualTo(200));
        }

        [Test]
        public void AddMergeScore_NegativeAltitudeIsTreatedAsZero()
        {
            int altitude = ScoreRules.AddMergeScore(-20, 2, false, 100, 250, 300);

            Assert.That(altitude, Is.EqualTo(100));
        }

        [TestCase(0, 200, 200)]
        [TestCase(500, 200, 700)]
        [TestCase(int.MaxValue, 200, int.MaxValue)]
        [TestCase(-50, 200, 200)]
        [TestCase(500, -200, 500)]
        public void AddTargetBonus_ClampsInputsAndSaturatesAltitude(int altitude, int bonus, int expected)
        {
            Assert.That(ScoreRules.AddTargetBonus(altitude, bonus), Is.EqualTo(expected));
        }
    }
}