using UnityEngine;

namespace Cloudburst.Core
{
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Cloudburst/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        public const int CloudColorCount = 3;
        public const int FirstCloudTier = 1;

        private const float MinimumSpawnInterval = 0.01f;
        private const float MinimumCloudRadius = 0.01f;

        [Header("Spawning")]
        [SerializeField, Min(MinimumSpawnInterval)] private float spawnInterval = 0.9f;
        [SerializeField, Min(1)] private int pooledCloudCount = 40;

        [Header("Clouds")]
        [SerializeField] private Color firstCloudColor = new(0.45f, 0.8f, 1f);
        [SerializeField] private Color secondCloudColor = new(1f, 0.72f, 0.4f);
        [SerializeField] private Color thirdCloudColor = new(0.75f, 0.55f, 1f);
        [SerializeField, Min(MinimumCloudRadius)] private float[] cloudRadiiPerTier = { 0.45f, 0.65f, 0.85f };
        [SerializeField, Min(0f)] private float sinkSpeed = 0.25f;
        [SerializeField, Min(0f)] private float linearDrag = 0.1f;

        [Header("Wind")]
        [SerializeField, Min(0f)] private float windRadius = 3f;
        [SerializeField, Min(0f)] private float windStrength = 8f;

        public float SpawnInterval => Mathf.Max(spawnInterval, MinimumSpawnInterval);
        public int PooledCloudCount => Mathf.Max(pooledCloudCount, 1);
        public float SinkSpeed => Mathf.Max(sinkSpeed, 0f);
        public float LinearDrag => Mathf.Max(linearDrag, 0f);
        public float WindRadius => Mathf.Max(windRadius, 0f);
        public float WindStrength => Mathf.Max(windStrength, 0f);

        public Color GetCloudColor(int colorId)
        {
            return colorId switch
            {
                1 => secondCloudColor,
                2 => thirdCloudColor,
                _ => firstCloudColor
            };
        }

        public float GetCloudRadius(int tier)
        {
            if (cloudRadiiPerTier == null || cloudRadiiPerTier.Length == 0)
            {
                return MinimumCloudRadius;
            }

            int radiusIndex = Mathf.Clamp(tier - FirstCloudTier, 0, cloudRadiiPerTier.Length - 1);
            return Mathf.Max(cloudRadiiPerTier[radiusIndex], MinimumCloudRadius);
        }
    }
}