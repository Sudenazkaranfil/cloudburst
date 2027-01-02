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

        public static int ApplyFlightLinePenalty(int currentAltitude, int tier, int penaltyPerTier)
        {
            long safeAltitude = Math.Max(currentAltitude, 0);
            long safePenalty = (long)Math.Max(tier, 0) * Math.Max(penaltyPerTier, 0);
            return (int)Math.Max(safeAltitude - safePenalty, 0L);
        }

        public static int AddTargetBonus(int currentAltitude, int targetBonus)
        {
            long altitude = (long)Math.Max(currentAltitude, 0) + Math.Max(targetBonus, 0);
            return (int)Math.Min(altitude, int.MaxValue);
        }
    }
}