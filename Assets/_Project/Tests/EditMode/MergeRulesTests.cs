using Cloudburst.Gameplay;
using NUnit.Framework;

namespace Cloudburst.Tests
{
    public sealed class MergeRulesTests
    {
        [Test]
        public void TryMerge_SameColorCloudsWithTierOneAndOne_ReturnsTierTwoWithoutStorm()
        {
            bool canMerge = MergeRules.TryMerge(0, 1, true, 0, 1, false, 4, out int resultTier, out bool isStorm);

            Assert.That(canMerge, Is.True);
            Assert.That(resultTier, Is.EqualTo(2));
            Assert.That(isStorm, Is.False);
        }

        [Test]
        public void TryMerge_DifferentColors_ReturnsFalse()
        {
            bool canMerge = MergeRules.TryMerge(0, 1, true, 1, 1, true, 4, out int resultTier, out bool isStorm);

            Assert.That(canMerge, Is.False);
            Assert.That(resultTier, Is.EqualTo(0));
            Assert.That(isStorm, Is.False);
        }

        [Test]
        public void TryMerge_SameColorCloudsWithTierTwoAndOne_ReturnsTierThreeWithoutStorm()
        {
            bool canMerge = MergeRules.TryMerge(1, 2, false, 1, 1, true, 4, out int resultTier, out bool isStorm);

            Assert.That(canMerge, Is.True);
            Assert.That(resultTier, Is.EqualTo(3));
            Assert.That(isStorm, Is.False);
        }

        [TestCase(2, 2)]
        [TestCase(3, 1)]
        public void TryMerge_ResultAtStormThreshold_ReturnsStorm(int tierA, int tierB)
        {
            bool canMerge = MergeRules.TryMerge(2, tierA, true, 2, tierB, false, 4, out int resultTier, out bool isStorm);

            Assert.That(canMerge, Is.True);
            Assert.That(resultTier, Is.EqualTo(4));
            Assert.That(isStorm, Is.True);
        }

        [Test]
        public void TryMerge_UsesConfiguredStormThreshold()
        {
            bool canMerge = MergeRules.TryMerge(0, 2, true, 0, 2, false, 5, out int resultTier, out bool isStorm);

            Assert.That(canMerge, Is.True);
            Assert.That(resultTier, Is.EqualTo(4));
            Assert.That(isStorm, Is.False);
        }

        [Test]
        public void TryMerge_SameColorCloudsWithoutCharge_ReturnsFalse()
        {
            bool canMerge = MergeRules.TryMerge(0, 1, false, 0, 1, false, 4, out int resultTier, out bool isStorm);

            Assert.That(canMerge, Is.False);
            Assert.That(resultTier, Is.EqualTo(0));
            Assert.That(isStorm, Is.False);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void TryMerge_SameColorCloudsWithEitherCloudCharged_ReturnsTrue(bool isChargedA, bool isChargedB)
        {
            bool canMerge = MergeRules.TryMerge(0, 1, isChargedA, 0, 1, isChargedB, 4, out int resultTier, out bool isStorm);

            Assert.That(canMerge, Is.True);
            Assert.That(resultTier, Is.EqualTo(2));
            Assert.That(isStorm, Is.False);
        }

        [Test]
        public void GetMergedChargeDuration_PreservesLongestRemainingCharge()
        {
            float remaining = CloudChargeRules.GetMergedRemaining(0.5f, 1.25f);

            Assert.That(remaining, Is.EqualTo(1.25f));
        }

        [Test]
        public void RefreshCharge_UsesConfiguredDurationAndZeroDisablesCharge()
        {
            Assert.That(CloudChargeRules.Refresh(1.5f), Is.EqualTo(1.5f));
            Assert.That(CloudChargeRules.Refresh(0f), Is.EqualTo(0f));
        }

        [Test]
        public void TickCharge_ExpiresAtZeroAndReportsChargeOnlyWhileTimeRemains()
        {
            float remaining = CloudChargeRules.Tick(1.5f, 0.5f);

            Assert.That(remaining, Is.EqualTo(1f));
            Assert.That(CloudChargeRules.IsCharged(remaining), Is.True);
            Assert.That(CloudChargeRules.Tick(remaining, 1f), Is.EqualTo(0f));
            Assert.That(CloudChargeRules.IsCharged(0f), Is.False);
        }
    }
}