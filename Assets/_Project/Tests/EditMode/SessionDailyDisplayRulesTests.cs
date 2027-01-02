using Cloudburst.UI;
using NUnit.Framework;

namespace Cloudburst.Tests
{
    public sealed class SessionDailyDisplayRulesTests
    {
        [TestCase(false, false, false)]
        [TestCase(false, true, false)]
        [TestCase(true, true, false)]
        [TestCase(true, false, true)]
        public void ShouldShowGameOverDailyDisplay_OnlyAfterInitialsAreClosed(
            bool isGameOver,
            bool isInitialsEntryOpen,
            bool expected)
        {
            Assert.That(
                SessionDailyDisplayRules.ShouldShowGameOverDailyDisplay(isGameOver, isInitialsEntryOpen),
                Is.EqualTo(expected));
        }
    }
}