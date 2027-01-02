namespace Cloudburst.UI
{
    public static class SessionDailyDisplayRules
    {
        public static bool ShouldShowGameOverDailyDisplay(bool isGameOver, bool isInitialsEntryOpen)
        {
            return isGameOver && !isInitialsEntryOpen;
        }
    }
}