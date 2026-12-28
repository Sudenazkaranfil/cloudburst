namespace Cloudburst.Gameplay
{
    public static class MergeRules
    {
        public static bool TryMerge(
            int colorIdA,
            int tierA,
            bool isChargedA,
            int colorIdB,
            int tierB,
            bool isChargedB,
            int stormThreshold,
            out int resultTier,
            out bool isStorm)
        {
            resultTier = 0;
            isStorm = false;

            if (colorIdA != colorIdB || tierA < 1 || tierB < 1 || (!isChargedA && !isChargedB))
            {
                return false;
            }

            resultTier = tierA + tierB;
            isStorm = resultTier >= stormThreshold;
            return true;
        }
    }

    public static class CloudChargeRules
    {
        public static float Refresh(float chargeDuration)
        {
            return chargeDuration > 0f ? chargeDuration : 0f;
        }

        public static float Tick(float remainingSeconds, float elapsedSeconds)
        {
            if (remainingSeconds <= 0f)
            {
                return 0f;
            }

            float nextRemaining = remainingSeconds - (elapsedSeconds > 0f ? elapsedSeconds : 0f);
            return nextRemaining > 0f ? nextRemaining : 0f;
        }

        public static bool IsCharged(float remainingSeconds)
        {
            return remainingSeconds > 0f;
        }

        public static float GetMergedRemaining(float remainingSecondsA, float remainingSecondsB)
        {
            float safeRemainingA = remainingSecondsA > 0f ? remainingSecondsA : 0f;
            float safeRemainingB = remainingSecondsB > 0f ? remainingSecondsB : 0f;
            return safeRemainingA > safeRemainingB ? safeRemainingA : safeRemainingB;
        }
    }
}