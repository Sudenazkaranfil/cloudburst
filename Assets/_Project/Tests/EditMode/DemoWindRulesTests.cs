using Cloudburst.Gameplay;
using NUnit.Framework;

namespace Cloudburst.Tests
{
    public sealed class DemoWindRulesTests
    {
        [Test]
        public void FindNearestSameColourIndex_ReturnsClosestMatchingCloud()
        {
            DemoCloudCandidate[] clouds =
            {
                new(1, 0f, 0f),
                new(2, 0.1f, 0f),
                new(1, 4f, 0f),
                new(1, 1f, 0f)
            };

            int targetIndex = DemoWindRules.FindNearestSameColourIndex(clouds, clouds.Length, 0);

            Assert.That(targetIndex, Is.EqualTo(3));
        }

        [Test]
        public void FindNearestSameColourIndex_ReturnsMinusOneWhenNoPartnerExists()
        {
            DemoCloudCandidate[] clouds =
            {
                new(1, 0f, 0f),
                new(2, 1f, 0f)
            };

            Assert.That(DemoWindRules.FindNearestSameColourIndex(clouds, clouds.Length, 0), Is.EqualTo(-1));
        }

        [Test]
        public void FindNearestSameColourIndex_RejectsInvalidSourceIndex()
        {
            Assert.That(DemoWindRules.FindNearestSameColourIndex(null, 0, 0), Is.EqualTo(-1));
            Assert.That(DemoWindRules.FindNearestSameColourIndex(new DemoCloudCandidate[0], 0, 0), Is.EqualTo(-1));
        }

        [Test]
        public void FindNearestSameColourIndex_IgnoresStaleCandidatesAfterCount()
        {
            DemoCloudCandidate[] clouds =
            {
                new(1, 0f, 0f),
                new(2, 1f, 0f),
                new(1, 0.1f, 0f)
            };

            Assert.That(DemoWindRules.FindNearestSameColourIndex(clouds, 2, 0), Is.EqualTo(-1));
        }
    }
}