using Cloudburst.Core;
using NUnit.Framework;

namespace Cloudburst.Tests
{
    public sealed class BoothTimingTests
    {
        [Test]
        public void AdvanceReady_AttractsAtBoundaryAndPointerActivityResetsTimer()
        {
            BoothTiming timing = new(3f, 12f, 15f);

            Assert.That(timing.AdvanceReady(2f, false), Is.False);
            Assert.That(timing.AdvanceReady(0.5f, true), Is.False);
            Assert.That(timing.AdvanceReady(2.5f, false), Is.False);
            Assert.That(timing.AdvanceReady(0.5f, false), Is.True);
        }

        [Test]
        public void AdvancePlaying_ResetsOnInputAndTimesOutAtBoundary()
        {
            BoothTiming timing = new(3f, 12f, 15f);

            Assert.That(timing.AdvancePlaying(11f, false), Is.False);
            Assert.That(timing.AdvancePlaying(0.5f, true), Is.False);
            Assert.That(timing.AdvancePlaying(11.5f, false), Is.False);
            Assert.That(timing.AdvancePlaying(0.5f, false), Is.True);
        }

        [Test]
        public void AdvanceGameOver_TimesOutAndCanBeReset()
        {
            BoothTiming timing = new(3f, 12f, 15f);

            Assert.That(timing.AdvanceGameOver(14.5f), Is.False);
            timing.ResetGameOver();
            Assert.That(timing.AdvanceGameOver(14.5f), Is.False);
            Assert.That(timing.AdvanceGameOver(0.5f), Is.True);
        }

        [Test]
        public void AdvanceMethods_ClampNegativeDeltasAndZeroTimeoutsAreImmediate()
        {
            BoothTiming timing = new(-1f, 0f, -1f);

            Assert.That(timing.AdvanceReady(-1f, false), Is.True);
            Assert.That(timing.AdvancePlaying(-1f, false), Is.True);
            Assert.That(timing.AdvanceGameOver(-1f), Is.True);
        }
    }
}