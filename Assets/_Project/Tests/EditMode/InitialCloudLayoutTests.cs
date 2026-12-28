using Cloudburst.Gameplay;
using NUnit.Framework;

namespace Cloudburst.Tests
{
    public sealed class InitialCloudLayoutTests
    {
        [Test]
        public void CreateGridPositions_ProducesClearanceWithinBounds()
        {
            const float leftEdge = -5f;
            const float rightEdge = 5f;
            const float bottomEdge = -2f;
            const float topEdge = 8f;
            const float radius = 0.5f;
            const float clearance = 0.2f;
            float minimumDistanceSquared = (radius * 2f + clearance) * (radius * 2f + clearance);

            CloudSpawnPosition[] positions = InitialCloudLayout.CreateGridPositions(
                leftEdge,
                rightEdge,
                bottomEdge,
                topEdge,
                radius,
                clearance);

            Assert.That(positions, Is.Not.Empty);
            for (int firstIndex = 0; firstIndex < positions.Length; firstIndex++)
            {
                CloudSpawnPosition first = positions[firstIndex];
                Assert.That(first.X - radius, Is.GreaterThanOrEqualTo(leftEdge));
                Assert.That(first.X + radius, Is.LessThanOrEqualTo(rightEdge));
                Assert.That(first.Y - radius, Is.GreaterThanOrEqualTo(bottomEdge));
                Assert.That(first.Y + radius, Is.LessThanOrEqualTo(topEdge));

                for (int secondIndex = firstIndex + 1; secondIndex < positions.Length; secondIndex++)
                {
                    float deltaX = first.X - positions[secondIndex].X;
                    float deltaY = first.Y - positions[secondIndex].Y;
                    Assert.That(
                        deltaX * deltaX + deltaY * deltaY,
                        Is.GreaterThanOrEqualTo(minimumDistanceSquared - 0.0001f));
                }
            }
        }

        [Test]
        public void CreateGridPositions_TooSmallOrReversedBounds_ReturnsNoPositions()
        {
            CloudSpawnPosition[] tooSmall = InitialCloudLayout.CreateGridPositions(0f, 0.5f, 0f, 0.5f, 0.5f, 0.1f);
            CloudSpawnPosition[] reversed = InitialCloudLayout.CreateGridPositions(2f, -2f, 0f, 4f, 0.5f, 0.1f);

            Assert.That(tooSmall, Is.Empty);
            Assert.That(reversed, Is.Empty);
        }

        [Test]
        public void Overlaps_IntersectingCirclesWithDifferentRadii_ReturnsTrue()
        {
            bool overlaps = CloudSpawnRules.Overlaps(0f, 0f, 0.75f, 1f, 0f, 0.5f);

            Assert.That(overlaps, Is.True);
        }

        [Test]
        public void Overlaps_TangentOrSeparatedCircles_ReturnsFalse()
        {
            bool tangent = CloudSpawnRules.Overlaps(0f, 0f, 0.5f, 1.5f, 0f, 1f);
            bool separated = CloudSpawnRules.Overlaps(0f, 0f, 0.5f, 1.51f, 0f, 1f);

            Assert.That(tangent, Is.False);
            Assert.That(separated, Is.False);
        }
    }
}