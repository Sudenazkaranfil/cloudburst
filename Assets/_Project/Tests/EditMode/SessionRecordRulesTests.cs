using Cloudburst.Core;
using NUnit.Framework;

namespace Cloudburst.Tests
{
    public sealed class SessionRecordRulesTests
    {
        [Test]
        public void IsNewRecord_FirstCompletedSessionIsAlwaysARecord()
        {
            Assert.That(SessionRecordRules.IsNewRecord(0, 0, false), Is.True);
        }

        [Test]
        public void IsNewRecord_RequiresAltitudeToBeatPreviousBest()
        {
            Assert.That(SessionRecordRules.IsNewRecord(120, 100, true), Is.True);
            Assert.That(SessionRecordRules.IsNewRecord(100, 100, true), Is.False);
            Assert.That(SessionRecordRules.IsNewRecord(80, 100, true), Is.False);
        }
    }
}