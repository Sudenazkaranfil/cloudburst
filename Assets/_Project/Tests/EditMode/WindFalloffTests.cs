using Cloudburst.Gameplay;
using NUnit.Framework;

namespace Cloudburst.Tests
{
    public sealed class WindFalloffTests
    {
        [Test]
        public void Calculate_AtWindOrigin_ReturnsFullStrength()
        {
            Assert.That(WindFalloff.Calculate(0f, 5f), Is.EqualTo(1f));
        }

        [Test]
        public void Calculate_HalfwayThroughRadius_ReturnsHalfStrength()
        {
            Assert.That(WindFalloff.Calculate(2.5f, 5f), Is.EqualTo(0.5f).Within(0.0001f));
        }

        [TestCase(5f, 5f)]
        [TestCase(6f, 5f)]
        public void Calculate_AtOrBeyondRadius_ReturnsNoStrength(float distance, float radius)
        {
            Assert.That(WindFalloff.Calculate(distance, radius), Is.EqualTo(0f));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void Calculate_NonPositiveRadius_ReturnsNoStrength(float radius)
        {
            Assert.That(WindFalloff.Calculate(0f, radius), Is.EqualTo(0f));
        }
    }
}