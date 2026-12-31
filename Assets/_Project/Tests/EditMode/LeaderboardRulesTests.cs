using Cloudburst.Core;
using NUnit.Framework;

namespace Cloudburst.Tests
{
    public sealed class LeaderboardRulesTests
    {
        [Test]
        public void Qualifies_RequiresPositiveAltitudeAndBeatsTheTopTenCutoff()
        {
            Assert.That(LeaderboardRules.Qualifies(0), Is.False);
            Assert.That(LeaderboardRules.Qualifies(1), Is.True);

            DailyLeaderboardData data = DailyLeaderboardRules.CreateEmpty("2026-12-31");
            for (int score = 1; score <= 10; score++)
            {
                data = LeaderboardRules.AddEntry(data, new LeaderboardEntry("AAA", score * 100, "10:00"));
            }

            Assert.That(LeaderboardRules.Qualifies(100, data.Entries), Is.False);
            Assert.That(LeaderboardRules.Qualifies(101, data.Entries), Is.True);
        }

        [Test]
        public void AddEntry_SortsByAltitudeAndKeepsOnlyTen()
        {
            DailyLeaderboardData data = DailyLeaderboardRules.CreateEmpty("2026-12-31");
            for (int score = 1; score <= 10; score++)
            {
                data = LeaderboardRules.AddEntry(data, new LeaderboardEntry("AAA", score * 100, "10:00"));
            }

            data = LeaderboardRules.AddEntry(data, new LeaderboardEntry("BBB", 500, "10:01"));

            Assert.That(data.Entries.Count, Is.EqualTo(10));
            Assert.That(data.Entries[0].Altitude, Is.EqualTo(1000));
            Assert.That(data.Entries[5].Altitude, Is.EqualTo(500));
            Assert.That(data.Entries[9].Altitude, Is.EqualTo(200));
        }

        [Test]
        public void AddEntry_RejectsInvalidInitialsAndZeroAltitude()
        {
            DailyLeaderboardData data = DailyLeaderboardRules.CreateEmpty("2026-12-31");

            Assert.That(LeaderboardRules.AddEntry(data, new LeaderboardEntry("AB", 100, "10:00")).Entries, Is.Empty);
            Assert.That(LeaderboardRules.AddEntry(data, new LeaderboardEntry("AB1", 100, "10:00")).Entries, Is.Empty);
            Assert.That(LeaderboardRules.AddEntry(data, new LeaderboardEntry("ABC", 0, "10:00")).Entries, Is.Empty);
        }

        [Test]
        public void AddSessionAltitude_SumsScoresAndSignalsSpaceOnlyOnce()
        {
            DailyLeaderboardData data = DailyLeaderboardRules.CreateEmpty("2026-12-31");
            DailySessionResult first = DailyLeaderboardRules.AddSessionAltitude(data, 60000, 100000);
            DailySessionResult second = DailyLeaderboardRules.AddSessionAltitude(first.Data, 40000, 100000);
            DailySessionResult third = DailyLeaderboardRules.AddSessionAltitude(second.Data, 5000, 100000);

            Assert.That(first.ReachedSpace, Is.False);
            Assert.That(second.ReachedSpace, Is.True);
            Assert.That(third.ReachedSpace, Is.False);
            Assert.That(third.Data.BoothTotalAltitude, Is.EqualTo(105000));

            DailyLeaderboardData reset = DailyLeaderboardRules.Reset(third.Data);
            Assert.That(reset.BoothTotalAltitude, Is.Zero);
            Assert.That(reset.SpaceReached, Is.True);
        }

        [Test]
        public void Json_RoundTripsDataAndStartsEmptyForAnotherDateOrCorruptPayload()
        {
            DailyLeaderboardData data = DailyLeaderboardRules.AddSessionAltitude(
                DailyLeaderboardRules.CreateEmpty("2026-12-31"), 100000, 100000).Data;
            data = LeaderboardRules.AddEntry(data, new LeaderboardEntry("ABC", 1200, "11:02"));
            string json = DailyLeaderboardJson.Serialize(data);

            DailyLeaderboardData restored = DailyLeaderboardJson.Deserialize(json, "2026-12-31", 10);
            DailyLeaderboardData nextDay = DailyLeaderboardJson.Deserialize(json, "2027-01-01", 10);
            DailyLeaderboardData corrupt = DailyLeaderboardJson.Deserialize("{broken", "2026-12-31", 10);

            Assert.That(restored.BoothTotalAltitude, Is.EqualTo(100000));
            Assert.That(restored.SpaceReached, Is.True);
            Assert.That(restored.Entries.Count, Is.EqualTo(1));
            Assert.That(restored.Entries[0].Initials, Is.EqualTo("ABC"));
            Assert.That(restored.Entries[0].Time, Is.EqualTo("11:02"));
            Assert.That(nextDay.BoothTotalAltitude, Is.Zero);
            Assert.That(nextDay.Entries, Is.Empty);
            Assert.That(corrupt.Entries, Is.Empty);
            Assert.That(corrupt.BoothTotalAltitude, Is.Zero);
        }
    }
}