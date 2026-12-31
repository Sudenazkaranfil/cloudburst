using System;
using System.Collections.Generic;

namespace Cloudburst.Core
{
    public sealed class LeaderboardEntry
    {
        public LeaderboardEntry(string initials, int altitude, string time)
        {
            Initials = initials ?? string.Empty;
            Altitude = altitude;
            Time = time ?? string.Empty;
        }

        public string Initials { get; }
        public int Altitude { get; }
        public string Time { get; }
    }

    public sealed class DailyLeaderboardData
    {
        private readonly LeaderboardEntry[] _entries;

        internal DailyLeaderboardData(string date, int boothTotalAltitude, bool spaceReached, IReadOnlyList<LeaderboardEntry> entries)
        {
            Date = date ?? string.Empty;
            BoothTotalAltitude = Math.Max(boothTotalAltitude, 0);
            SpaceReached = spaceReached;
            _entries = new LeaderboardEntry[entries == null ? 0 : entries.Count];
            for (int index = 0; index < _entries.Length; index++)
            {
                _entries[index] = entries[index];
            }
        }

        public string Date { get; }
        public int BoothTotalAltitude { get; }
        public bool SpaceReached { get; }
        public IReadOnlyList<LeaderboardEntry> Entries => _entries;
    }

    public static class LeaderboardRules
    {
        public const int InitialsLength = 3;
        public const int DefaultCapacity = 10;
        public const int AlphabetLength = 26;
        public const int LetterStep = 1;
        public const int SampleRowCount = 1;
        public const char FirstLetter = 'A';
        public const string DefaultInitials = "AAA";

        public static bool Qualifies(int altitude)
        {
            return altitude > 0;
        }

        public static bool Qualifies(int altitude, IReadOnlyList<LeaderboardEntry> entries, int capacity = DefaultCapacity)
        {
            if (!Qualifies(altitude) || capacity <= 0)
            {
                return false;
            }

            if (entries == null || entries.Count < capacity)
            {
                return true;
            }

            int lowestAltitude = int.MaxValue;
            for (int index = 0; index < entries.Count; index++)
            {
                LeaderboardEntry entry = entries[index];
                if (entry != null && entry.Altitude < lowestAltitude)
                {
                    lowestAltitude = entry.Altitude;
                }
            }

            return altitude > lowestAltitude;
        }

        public static bool HasValidInitials(string initials)
        {
            if (initials == null || initials.Length != InitialsLength)
            {
                return false;
            }

            for (int index = 0; index < initials.Length; index++)
            {
                char letter = initials[index];
                if (letter < 'A' || letter > 'Z')
                {
                    return false;
                }
            }

            return true;
        }

        public static bool IsValidEntry(LeaderboardEntry entry)
        {
            return entry != null && HasValidInitials(entry.Initials) && entry.Altitude > 0 &&
                   !string.IsNullOrWhiteSpace(entry.Time);
        }

        public static DailyLeaderboardData AddEntry(DailyLeaderboardData data, LeaderboardEntry entry, int capacity = DefaultCapacity)
        {
            if (data == null || !IsValidEntry(entry) || !Qualifies(entry.Altitude, data.Entries, capacity))
            {
                return data;
            }

            var entries = new List<LeaderboardEntry>(data.Entries.Count + 1);
            for (int index = 0; index < data.Entries.Count; index++)
            {
                entries.Add(data.Entries[index]);
            }

            entries.Add(entry);
            entries.Sort(CompareEntries);
            if (entries.Count > capacity)
            {
                entries.RemoveRange(capacity, entries.Count - capacity);
            }

            return new DailyLeaderboardData(data.Date, data.BoothTotalAltitude, data.SpaceReached, entries);
        }

        private static int CompareEntries(LeaderboardEntry left, LeaderboardEntry right)
        {
            int altitudeOrder = right.Altitude.CompareTo(left.Altitude);
            if (altitudeOrder != 0)
            {
                return altitudeOrder;
            }

            int timeOrder = string.Compare(left.Time, right.Time, StringComparison.Ordinal);
            return timeOrder != 0 ? timeOrder : string.Compare(left.Initials, right.Initials, StringComparison.Ordinal);
        }
    }

    public sealed class DailySessionResult
    {
        internal DailySessionResult(DailyLeaderboardData data, bool reachedSpace)
        {
            Data = data;
            ReachedSpace = reachedSpace;
        }

        public DailyLeaderboardData Data { get; }
        public bool ReachedSpace { get; }
    }

    public static class DailyLeaderboardRules
    {
        public const int MetersPerKilometre = 1000;
        public static DailyLeaderboardData CreateEmpty(string date)
        {
            return new DailyLeaderboardData(date, 0, false, Array.Empty<LeaderboardEntry>());
        }

        public static DailySessionResult AddSessionAltitude(DailyLeaderboardData data, int altitude, int goalAltitude)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            long total = (long)data.BoothTotalAltitude + Math.Max(altitude, 0);
            int nextAltitude = total > int.MaxValue ? int.MaxValue : (int)total;
            bool reachedSpace = !data.SpaceReached && goalAltitude > 0 &&
                                data.BoothTotalAltitude < goalAltitude && nextAltitude >= goalAltitude;
            var nextData = new DailyLeaderboardData(data.Date, nextAltitude, data.SpaceReached || reachedSpace, data.Entries);
            return new DailySessionResult(nextData, reachedSpace);
        }

        public static DailyLeaderboardData Reset(DailyLeaderboardData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            return new DailyLeaderboardData(data.Date, 0, data.SpaceReached, Array.Empty<LeaderboardEntry>());
        }
    }
}