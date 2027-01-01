using System;
using System.Collections.Generic;
using Cloudburst.Core;

namespace Cloudburst.Booth
{
    public static class BoothMonitorRules
    {
        public static int SelectNewestVisibleEntryIndex(IReadOnlyList<LeaderboardEntry> entries, int visibleCount,
            LeaderboardEntry preferredEntry)
        {
            if (entries == null || visibleCount <= 0)
            {
                return -1;
            }

            int entryCount = Math.Min(entries.Count, visibleCount);
            for (int index = 0; index < entryCount; index++)
            {
                if (ReferenceEquals(entries[index], preferredEntry) && preferredEntry != null)
                {
                    return index;
                }
            }

            int newestIndex = -1;
            string newestTime = string.Empty;
            for (int index = 0; index < entryCount; index++)
            {
                LeaderboardEntry entry = entries[index];
                if (entry == null)
                {
                    continue;
                }

                if (newestIndex < 0 || string.CompareOrdinal(entry.Time, newestTime) > 0)
                {
                    newestIndex = index;
                    newestTime = entry.Time;
                }
            }

            return newestIndex;
        }
    }
}