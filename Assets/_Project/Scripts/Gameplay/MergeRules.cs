namespace Cloudburst.Gameplay
{
    public static class MergeRules
    {
        public static bool TryMerge(
            int colorIdA,
            int tierA,
            int colorIdB,
            int tierB,
            int stormThreshold,
            out int resultTier,
            out bool isStorm)
        {
            resultTier = 0;
            isStorm = false;

            if (colorIdA != colorIdB || tierA < 1 || tierB < 1)
            {
                return false;
            }

            resultTier = tierA + tierB;
            isStorm = resultTier >= stormThreshold;
            return true;
        }
    }
}