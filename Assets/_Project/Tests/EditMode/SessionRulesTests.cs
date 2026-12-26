using Cloudburst.Core;
using NUnit.Framework;

namespace Cloudburst.Tests
{
    public sealed class SessionRulesTests
    {
        [Test]
        public void AdvanceTime_SubtractsElapsedTime()
        {
            Assert.That(SessionRules.AdvanceTime(60f, 2f), Is.EqualTo(58f).Within(0.0001f));
        }

        [Test]
        public void AdvanceTime_ClampsAtZero()
        {
            Assert.That(SessionRules.AdvanceTime(1f, 2f), Is.Zero);
        }

        [Test]
        public void GetProgress_ReturnsStartAndEndBoundaries()
        {
            Assert.That(SessionRules.GetProgress(60f, 60f), Is.Zero);
            Assert.That(SessionRules.GetProgress(60f, 0f), Is.EqualTo(1f));
        }

        [Test]
        public void GetProgress_HalfwayThroughSession_ReturnsHalfProgress()
        {
            Assert.That(SessionRules.GetProgress(60f, 30f), Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void GetProgress_ClampsTimeOutsideSessionRange()
        {
            Assert.That(SessionRules.GetProgress(60f, 80f), Is.Zero);
            Assert.That(SessionRules.GetProgress(60f, -1f), Is.EqualTo(1f));
        }
    }
}