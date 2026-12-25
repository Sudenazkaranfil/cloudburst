using System;
using System.Collections.Generic;
using Cloudburst.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Cloudburst.Gameplay
{
    public sealed class CloudSpawner : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private Cloud cloudPrefab;
        [SerializeField] private Camera worldCamera;

        private readonly Stack<Cloud> _availableClouds = new();
        private readonly List<Cloud> _activeClouds = new();
        private readonly HashSet<Cloud> _activeCloudSet = new();
        private readonly Queue<Vector2> _pendingStormPositions = new();
        private float _spawnTimer;
        private bool _isReady;

        public event Action<Cloud> CloudSpawned;
        public event Action<Cloud> CloudReturned;
        public event Action<int, Vector2> CloudsMerged;
        public event Action<Vector2> StormTriggered;

        public GameConfig Config => config;
        public IReadOnlyList<Cloud> ActiveClouds => _activeClouds;
        public float CloudPlaneZ => cloudPrefab != null ? cloudPrefab.transform.position.z : transform.position.z;

        private void Awake()
        {
            if (config == null || cloudPrefab == null || worldCamera == null)
            {
                Debug.LogError("CloudSpawner requires a GameConfig, cloud prefab, and camera.", this);
                enabled = false;
                return;
            }

            int poolCount = config.PooledCloudCount;
            _activeClouds.Capacity = poolCount;

            for (int index = 0; index < poolCount; index++)
            {
                Cloud cloud = Instantiate(cloudPrefab, transform);
                cloud.gameObject.SetActive(false);

                if (!cloud.Initialize(config))
                {
                    Debug.LogError("Cloud prefab needs a SpriteRenderer with a valid circle sprite.", cloud);
                    enabled = false;
                    return;
                }

                cloud.CloudsTouched += HandleCloudsTouched;
                _availableClouds.Push(cloud);
            }

            _isReady = true;
        }

        private void Start()
        {
            if (!_isReady)
            {
                return;
            }

            SpawnInitialClouds();
        }

        private void Update()
        {
            if (!_isReady)
            {
                return;
            }

            RecycleCloudsBelowView();

            _spawnTimer += Time.deltaTime;
            if (_spawnTimer >= config.SpawnInterval)
            {
                _spawnTimer -= config.SpawnInterval;
                SpawnCloud();
            }
        }

        private void FixedUpdate()
        {
            if (!_isReady)
            {
                return;
            }

            while (_pendingStormPositions.Count > 0)
            {
                ApplyStormForces(_pendingStormPositions.Dequeue());
            }
        }

        private void SpawnInitialClouds()
        {
            int initialCloudCount = Mathf.Min(config.InitialCloudCount, _availableClouds.Count);
            float radius = config.GetCloudRadius(GameConfig.FirstCloudTier);

            for (int index = 0; index < initialCloudCount; index++)
            {
                SpawnCloudAt(GetInitialSpawnPosition(radius));
            }
        }

        private void SpawnCloud()
        {
            if (_availableClouds.Count == 0)
            {
                return;
            }

            float radius = config.GetCloudRadius(GameConfig.FirstCloudTier);
            SpawnCloudAt(GetSpawnPosition(radius));
        }

        private void SpawnCloudAt(Vector3 position)
        {
            if (_availableClouds.Count == 0)
            {
                return;
            }

            Cloud cloud = _availableClouds.Pop();
            int colorId = Random.Range(0, GameConfig.CloudColorCount);
            cloud.Activate(colorId, position);
            _activeClouds.Add(cloud);
            _activeCloudSet.Add(cloud);
            CloudSpawned?.Invoke(cloud);
        }

        private Vector3 GetInitialSpawnPosition(float radius)
        {
            float depth = CloudPlaneZ - worldCamera.transform.position.z;
            Vector3 leftTop = worldCamera.ViewportToWorldPoint(new Vector3(0f, 1f, depth));
            Vector3 rightTop = worldCamera.ViewportToWorldPoint(new Vector3(1f, 1f, depth));
            float leftEdge = Mathf.Min(leftTop.x, rightTop.x);
            float rightEdge = Mathf.Max(leftTop.x, rightTop.x);
            float minimumX = leftEdge + radius;
            float maximumX = rightEdge - radius;
            float x = maximumX >= minimumX
                ? Random.Range(minimumX, maximumX)
                : (leftEdge + rightEdge) * 0.5f;

            Vector3 spawnRegionBottom = worldCamera.ViewportToWorldPoint(
                new Vector3(0.5f, GameConfig.InitialSpawnBottomViewportY, depth));
            Vector3 topCenter = worldCamera.ViewportToWorldPoint(new Vector3(0.5f, 1f, depth));
            float minimumY = spawnRegionBottom.y + radius;
            float maximumY = topCenter.y - radius;
            float y = maximumY >= minimumY
                ? Random.Range(minimumY, maximumY)
                : (spawnRegionBottom.y + topCenter.y) * 0.5f;

            return new Vector3(x, y, CloudPlaneZ);
        }

        private Vector3 GetSpawnPosition(float radius)
        {
            float depth = CloudPlaneZ - worldCamera.transform.position.z;
            Vector3 leftTop = worldCamera.ViewportToWorldPoint(new Vector3(0f, 1f, depth));
            Vector3 rightTop = worldCamera.ViewportToWorldPoint(new Vector3(1f, 1f, depth));
            float leftEdge = Mathf.Min(leftTop.x, rightTop.x);
            float rightEdge = Mathf.Max(leftTop.x, rightTop.x);
            float minimumX = leftEdge + radius;
            float maximumX = rightEdge - radius;
            float x = maximumX >= minimumX
                ? Random.Range(minimumX, maximumX)
                : (leftEdge + rightEdge) * 0.5f;

            Vector3 topCenter = worldCamera.ViewportToWorldPoint(new Vector3(0.5f, 1f, depth));
            return new Vector3(x, topCenter.y + radius, CloudPlaneZ);
        }

        private void RecycleCloudsBelowView()
        {
            float depth = CloudPlaneZ - worldCamera.transform.position.z;
            float bottomEdge = worldCamera.ViewportToWorldPoint(new Vector3(0.5f, 0f, depth)).y;

            for (int index = _activeClouds.Count - 1; index >= 0; index--)
            {
                Cloud cloud = _activeClouds[index];
                if (cloud.transform.position.y + cloud.WorldRadius >= bottomEdge)
                {
                    continue;
                }

                ReturnCloud(cloud);
            }
        }

        private void HandleCloudsTouched(Cloud firstCloud, Cloud secondCloud)
        {
            if (!_activeCloudSet.Contains(firstCloud) || !_activeCloudSet.Contains(secondCloud))
            {
                return;
            }

            if (!MergeRules.TryMerge(
                    firstCloud.ColorId,
                    firstCloud.Tier,
                    secondCloud.ColorId,
                    secondCloud.Tier,
                    config.StormThreshold,
                    out int resultTier,
                    out bool isStorm))
            {
                return;
            }

            Vector2 firstPosition = firstCloud.transform.position;
            Vector2 secondPosition = secondCloud.transform.position;
            Vector2 mergePosition = (firstPosition + secondPosition) * 0.5f;

            if (isStorm)
            {
                ReturnCloud(firstCloud);
                ReturnCloud(secondCloud);
                _pendingStormPositions.Enqueue(mergePosition);
                StormTriggered?.Invoke(mergePosition);
                return;
            }

            Vector2 averageVelocity = (firstCloud.Velocity + secondCloud.Velocity) * 0.5f;
            firstCloud.SetMergedState(resultTier, mergePosition, averageVelocity);
            ReturnCloud(secondCloud);
            CloudsMerged?.Invoke(resultTier, mergePosition);
        }

        private void ApplyStormForces(Vector2 center)
        {
            float stormRadius = config.StormRadius;
            float stormRadiusSquared = stormRadius * stormRadius;

            for (int index = 0; index < _activeClouds.Count; index++)
            {
                Cloud cloud = _activeClouds[index];
                Vector2 offset = (Vector2)cloud.transform.position - center;
                if (offset.sqrMagnitude > stormRadiusSquared)
                {
                    continue;
                }

                Vector2 direction = offset.sqrMagnitude > 0f ? offset.normalized : Vector2.up;
                cloud.ApplyImpulse(direction * config.StormForce);
            }
        }

        private void ReturnCloud(Cloud cloud)
        {
            if (!_activeCloudSet.Remove(cloud))
            {
                return;
            }

            _activeClouds.Remove(cloud);
            CloudReturned?.Invoke(cloud);
            cloud.Deactivate();
            _availableClouds.Push(cloud);
        }
    }
}