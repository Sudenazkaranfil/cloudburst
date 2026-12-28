using System;

namespace Cloudburst.Gameplay
{
    public readonly struct CloudSpawnPosition
    {
        public CloudSpawnPosition(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float X { get; }
        public float Y { get; }
    }

    public static class InitialCloudLayout
    {
        public static CloudSpawnPosition[] CreateGridPositions(
            float leftEdge,
            float rightEdge,
            float bottomEdge,
            float topEdge,
            float cloudRadius,
            float clearance)
        {
            if (!IsFinite(leftEdge) || !IsFinite(rightEdge) || !IsFinite(bottomEdge) || !IsFinite(topEdge) ||
                !IsFinite(cloudRadius) || !IsFinite(clearance) || rightEdge < leftEdge || topEdge < bottomEdge)
            {
                return Array.Empty<CloudSpawnPosition>();
            }

            float safeRadius = Math.Max(cloudRadius, 0f);
            float safeClearance = Math.Max(clearance, 0f);
            float spacing = safeRadius * 2f + safeClearance;
            if (spacing <= 0f || !IsFinite(spacing))
            {
                return Array.Empty<CloudSpawnPosition>();
            }

            float availableWidth = rightEdge - leftEdge - safeRadius * 2f;
            float availableHeight = topEdge - bottomEdge - safeRadius * 2f;
            if (availableWidth < 0f || availableHeight < 0f)
            {
                return Array.Empty<CloudSpawnPosition>();
            }

            double columnCount = Math.Floor(availableWidth / (double)spacing) + 1d;
            double rowCount = Math.Floor(availableHeight / (double)spacing) + 1d;
            if (columnCount > int.MaxValue || rowCount > int.MaxValue || columnCount * rowCount > int.MaxValue)
            {
                return Array.Empty<CloudSpawnPosition>();
            }

            int columns = (int)columnCount;
            int rows = (int)rowCount;
            CloudSpawnPosition[] positions = new CloudSpawnPosition[columns * rows];
            float firstX = leftEdge + safeRadius + (availableWidth - (columns - 1) * spacing) * 0.5f;
            float firstY = bottomEdge + safeRadius + (availableHeight - (rows - 1) * spacing) * 0.5f;

            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    int index = row * columns + column;
                    positions[index] = new CloudSpawnPosition(firstX + column * spacing, firstY + row * spacing);
                }
            }

            return positions;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }

    public static class CloudSpawnRules
    {
        public static bool Overlaps(
            float xA,
            float yA,
            float radiusA,
            float xB,
            float yB,
            float radiusB)
        {
            float deltaX = xA - xB;
            float deltaY = yA - yB;
            float combinedRadius = radiusA + radiusB;
            return deltaX * deltaX + deltaY * deltaY < combinedRadius * combinedRadius;
        }
    }
}