using System;

namespace Cloudburst.Gameplay
{
    public static class ScoreRules
    {
        public static int AddMergeScore(
            int currentAltitude,
            int resultingTier,
            bool isStorm,
            int tierTwoScore,
            int tierThreeScore,
            int stormScorePerTier)
        {
            int points = 0;
            if (isStorm)
            {
                points = (int)Math.Min((long)Math.Max(resultingTier, 0) * Math.Max(stormScorePerTier, 0), int.MaxValue);
            }
            else if (resultingTier == 2)
            {
                points = Math.Max(tierTwoScore, 0);
            }
            else if (resultingTier == 3)
            {
                points = Math.Max(tierThreeScore, 0);
            }

            long altitude = (long)Math.Max(currentAltitude, 0) + points;
            return (int)Math.Min(altitude, int.MaxValue);
        }

        public static int ApplyPenalty(int currentAltitude, int penalty)
        {
            int safeAltitude = Math.Max(currentAltitude, 0);
            int safePenalty = Math.Max(penalty, 0);
            return Math.Max(safeAltitude - safePenalty, 0);
        }
    }
}