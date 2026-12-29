namespace Cloudburst.Core
{
    public static class SessionRecordRules
    {
        public static bool IsNewRecord(int altitude, int bestAltitude, bool hasCompletedSession)
        {
            return !hasCompletedSession || altitude > bestAltitude;
        }
    }
}