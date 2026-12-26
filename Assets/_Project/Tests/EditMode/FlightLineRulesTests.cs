using Cloudburst.Gameplay;
using NUnit.Framework;

namespace Cloudburst.Tests
{
    public sealed class FlightLineRulesTests
    {
        [Test]
        public void HasCrossed_CloudBottomAtLine_IsTrue()
        {
            Assert.That(FlightLineRules.HasCrossed(0.15f, 0.15f), Is.True);
        }

        [Test]
        public void HasCrossed_CloudBottomBelowLine_IsTrue()
        {
            Assert.That(FlightLineRules.HasCrossed(0.14f, 0.15f), Is.True);
        }

        [Test]
        public void HasCrossed_CloudBottomAboveLine_IsFalse()
        {
            Assert.That(FlightLineRules.HasCrossed(0.16f, 0.15f), Is.False);
        }
    }
}