using Cloudburst.Gameplay;
using NUnit.Framework;

namespace Cloudburst.Tests
{
    public sealed class CameraShakeRulesTests
    {
        [Test]
        public void AddTrauma_AccumulatesAndClampsAtOne()
        {
            float trauma = CameraShakeRules.AddTrauma(0.4f, 0.35f);
            trauma = CameraShakeRules.AddTrauma(trauma, 0.5f);

            Assert.That(trauma, Is.EqualTo(1f));
        }

        [Test]
        public void DecayTrauma_SubtractsElapsedDecayAndClampsAtZero()
        {
            Assert.That(CameraShakeRules.DecayTrauma(0.8f, 2f, 0.3f), Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(CameraShakeRules.DecayTrauma(0.1f, 2f, 1f), Is.Zero);
        }

        [Test]
        public void GetShakeMagnitude_SquaresClampedTrauma()
        {
            Assert.That(CameraShakeRules.GetShakeMagnitude(0.5f), Is.EqualTo(0.25f));
            Assert.That(CameraShakeRules.GetShakeMagnitude(2f), Is.EqualTo(1f));
        }
    }
}