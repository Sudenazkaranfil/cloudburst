namespace Cloudburst.Gameplay
{
    public static class FlightLineRules
    {
        public static bool HasCrossed(float cloudBottomViewportY, float flightLineViewportY)
        {
            return cloudBottomViewportY <= flightLineViewportY;
        }
    }
}