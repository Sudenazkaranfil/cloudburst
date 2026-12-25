using Cloudburst.Gameplay;
using NUnit.Framework;

namespace Cloudburst.Tests
{
    public sealed class MergeRulesTests
    {
        [Test]
        public void TryMerge_SameColorCloudsWithTierOneAndOne_ReturnsTierTwoWithoutStorm()
        {
            bool canMerge = MergeRules.TryMerge(0, 1, 0, 1, 4, out int resultTier, out bool isStorm);

            Assert.That(canMerge, Is.True);
            Assert.That(resultTier, Is.EqualTo(2));
            Assert.That(isStorm, Is.False);
        }

        [Test]
        public void TryMerge_DifferentColors_ReturnsFalse()
        {
            bool canMerge = MergeRules.TryMerge(0, 1, 1, 1, 4, out int resultTier, out bool isStorm);

            Assert.That(canMerge, Is.False);
            Assert.That(resultTier, Is.EqualTo(0));
            Assert.That(isStorm, Is.False);
        }

        [Test]
        public void TryMerge_SameColorCloudsWithTierTwoAndOne_ReturnsTierThreeWithoutStorm()
        {
            bool canMerge = MergeRules.TryMerge(1, 2, 1, 1, 4, out int resultTier, out bool isStorm);

            Assert.That(canMerge, Is.True);
            Assert.That(resultTier, Is.EqualTo(3));
            Assert.That(isStorm, Is.False);
        }

        [TestCase(2, 2)]
        [TestCase(3, 1)]
        public void TryMerge_ResultAtStormThreshold_ReturnsStorm(int tierA, int tierB)
        {
            bool canMerge = MergeRules.TryMerge(2, tierA, 2, tierB, 4, out int resultTier, out bool isStorm);

            Assert.That(canMerge, Is.True);
            Assert.That(resultTier, Is.EqualTo(4));
            Assert.That(isStorm, Is.True);
        }

        [Test]
        public void TryMerge_UsesConfiguredStormThreshold()
        {
            bool canMerge = MergeRules.TryMerge(0, 2, 0, 2, 5, out int resultTier, out bool isStorm);

            Assert.That(canMerge, Is.True);
            Assert.That(resultTier, Is.EqualTo(4));
            Assert.That(isStorm, Is.False);
        }
    }
}