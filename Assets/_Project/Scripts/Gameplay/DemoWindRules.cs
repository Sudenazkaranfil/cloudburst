using System.Collections.Generic;

namespace Cloudburst.Gameplay
{
    public readonly struct DemoCloudCandidate
    {
        public DemoCloudCandidate(int colorId, float x, float y)
        {
            ColorId = colorId;
            X = x;
            Y = y;
        }

        public int ColorId { get; }
        public float X { get; }
        public float Y { get; }
    }

    public static class DemoWindRules
    {
        public static int FindNearestSameColourIndex(IReadOnlyList<DemoCloudCandidate> clouds, int count, int sourceIndex)
        {
            if (clouds == null || count < 0 || count > clouds.Count || sourceIndex < 0 || sourceIndex >= count)
            {
                return -1;
            }

            DemoCloudCandidate source = clouds[sourceIndex];
            int nearestIndex = -1;
            float nearestDistanceSquared = float.MaxValue;

            for (int index = 0; index < count; index++)
            {
                if (index == sourceIndex || clouds[index].ColorId != source.ColorId)
                {
                    continue;
                }

                float xDistance = clouds[index].X - source.X;
                float yDistance = clouds[index].Y - source.Y;
                float distanceSquared = xDistance * xDistance + yDistance * yDistance;
                if (distanceSquared >= nearestDistanceSquared)
                {
                    continue;
                }

                nearestDistanceSquared = distanceSquared;
                nearestIndex = index;
            }

            return nearestIndex;
        }
    }
}