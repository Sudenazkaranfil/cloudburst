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
        private Sprite _chargeGlowSprite;
        private Texture2D _chargeGlowTexture;
        private float _spawnTimer;
        private float _spawnInterval;
        private float _sinkSpeed;
        private bool _isReady;
        private bool _isSessionActive;
        private bool _isDemo;

        public event Action<Cloud> CloudSpawned;
        public event Action<Cloud> CloudReturned;
        public event Action<int, Vector2> CloudsMerged;
        public event Action<Vector2> StormTriggered;
        public event Action<int, Vector2> StormScored;
        public event Action<int, Vector2, Color> MergeVfxRequested;
        public event Action<int, Vector2, Color> StormVfxRequested;
        public event Action<int, Vector2> FlightLineCrossed;
        public event Action SessionReset;

        public GameConfig Config => config;
        public IReadOnlyList<Cloud> ActiveClouds => _activeClouds;
        public bool IsDemo => _isDemo;
        public float CloudPlaneZ => cloudPrefab != null ? cloudPrefab.transform.position.z : transform.position.z;

        private void Awake()
        {
            if (config == null || cloudPrefab == null || worldCamera == null)
            {
                Debug.LogError("CloudSpawner requires a GameConfig, cloud prefab, and camera.", this);
                enabled = false;
                return;
            }

            if (!config.HasAllCloudTierSprites)
            {
                Debug.LogError("CloudSpawner GameConfig must have a sprite assigned for each cloud tier.", this);
                enabled = false;
                return;
            }

            int poolCount = config.PooledCloudCount;
            _spawnInterval = config.SpawnIntervalStart;
            _sinkSpeed = config.SinkSpeedStart;
            _activeClouds.Capacity = poolCount;
            CreateChargeGlowSprite();

            for (int index = 0; index < poolCount; index++)
            {
                Cloud cloud = Instantiate(cloudPrefab, transform);
                cloud.gameObject.SetActive(false);

                if (!cloud.Initialize(config, _chargeGlowSprite))
                {
                    Debug.LogError("Cloud prefab could not initialize with the configured tier sprites and charge glow.", cloud);
                    enabled = false;
                    return;
                }

                cloud.CloudsTouched += HandleCloudsTouched;
                _availableClouds.Push(cloud);
            }

            _isReady = true;
        }

        public void BeginSession()
        {
            BeginActivity(false);
        }

        public void BeginDemo()
        {
            if (!_isReady)
            {
                return;
            }

            ResetSession();
            BeginActivity(true);
        }

        private void BeginActivity(bool isDemo)
        {
            if (!_isReady)
            {
                return;
            }

            _spawnTimer = 0f;
            _pendingStormPositions.Clear();
            _isDemo = isDemo;
            _isSessionActive = true;
            SetActiveCloudsGameplay(true);
            SetDifficulty(config.SpawnIntervalStart, config.SinkSpeedStart);
            SpawnInitialClouds();
        }

        public void ResetSession()
        {
            if (!_isReady)
            {
                return;
            }

            _isSessionActive = false;
            _isDemo = false;
            _spawnTimer = 0f;
            _pendingStormPositions.Clear();
            SetActiveCloudsGameplay(false);

            for (int index = _activeClouds.Count - 1; index >= 0; index--)
            {
                ReturnCloud(_activeClouds[index]);
            }

            SessionReset?.Invoke();
        }

        public void EndSession()
        {
            if (!_isReady)
            {
                return;
            }

            _isSessionActive = false;
            _isDemo = false;
            _pendingStormPositions.Clear();
            SetActiveCloudsGameplay(false);
        }

        public void SetDifficulty(float spawnInterval, float sinkSpeed)
        {
            _spawnInterval = Mathf.Max(spawnInterval, GameConfig.MinimumSpawnInterval);
            _sinkSpeed = Mathf.Max(sinkSpeed, 0f);

            for (int index = 0; index < _activeClouds.Count; index++)
            {
                _activeClouds[index].SetSinkSpeed(_sinkSpeed);
            }
        }

        private void Update()
        {
            if (!_isReady || !_isSessionActive)
            {
                return;
            }

            RecycleCloudsBelowFlightLine();

            _spawnTimer += Time.deltaTime;
            if (_spawnTimer >= _spawnInterval)
            {
                _spawnTimer -= _spawnInterval;
                SpawnCloud();
            }
        }

        private void FixedUpdate()
        {
            if (!_isReady || !_isSessionActive)
            {
                return;
            }

            float depth = CloudPlaneZ - worldCamera.transform.position.z;
            Vector3 leftTop = worldCamera.ViewportToWorldPoint(new Vector3(0f, 1f, depth));
            Vector3 rightTop = worldCamera.ViewportToWorldPoint(new Vector3(1f, 1f, depth));
            float leftEdge = Mathf.Min(leftTop.x, rightTop.x);
            float rightEdge = Mathf.Max(leftTop.x, rightTop.x);
            float topEdge = worldCamera.ViewportToWorldPoint(new Vector3(0.5f, 1f, depth)).y;

            for (int index = 0; index < _activeClouds.Count; index++)
            {
                _activeClouds[index].ApplyScreenBounds(leftEdge, rightEdge, topEdge, config.CloudScreenEdgeBounce);
            }

            while (_pendingStormPositions.Count > 0)
            {
                ApplyStormForces(_pendingStormPositions.Dequeue());
            }
        }

        private void SpawnInitialClouds()
        {
            float radius = config.GetCloudRadius(GameConfig.FirstCloudTier);
            float depth = CloudPlaneZ - worldCamera.transform.position.z;
            Vector3 leftTop = worldCamera.ViewportToWorldPoint(new Vector3(0f, 1f, depth));
            Vector3 rightTop = worldCamera.ViewportToWorldPoint(new Vector3(1f, 1f, depth));
            Vector3 regionBottom = worldCamera.ViewportToWorldPoint(
                new Vector3(0.5f, GameConfig.InitialSpawnBottomViewportY, depth));
            Vector3 topCenter = worldCamera.ViewportToWorldPoint(new Vector3(0.5f, 1f, depth));
            CloudSpawnPosition[] positions = InitialCloudLayout.CreateGridPositions(
                Mathf.Min(leftTop.x, rightTop.x),
                Mathf.Max(leftTop.x, rightTop.x),
                regionBottom.y,
                topCenter.y,
                radius,
                config.InitialCloudClearance);
            int initialCloudCount = Mathf.Min(config.InitialCloudCount, Mathf.Min(_availableClouds.Count, positions.Length));

            for (int index = 0; index < initialCloudCount; index++)
            {
                int selectedIndex = Random.Range(index, positions.Length);
                CloudSpawnPosition selectedPosition = positions[selectedIndex];
                positions[selectedIndex] = positions[index];
                positions[index] = selectedPosition;
                SpawnCloudAt(new Vector3(selectedPosition.X, selectedPosition.Y, CloudPlaneZ));
            }
        }

        private void SpawnCloud()
        {
            if (_availableClouds.Count == 0)
            {
                return;
            }

            float radius = config.GetCloudRadius(GameConfig.FirstCloudTier);
            if (TryGetSpawnPosition(radius, out Vector3 position))
            {
                SpawnCloudAt(position);
            }
        }

        private void SpawnCloudAt(Vector3 position)
        {
            float radius = config.GetCloudRadius(GameConfig.FirstCloudTier);
            if (_availableClouds.Count == 0 || HasCloudOverlap(position, radius))
            {
                return;
            }

            Cloud cloud = _availableClouds.Pop();
            int colorId = Random.Range(0, GameConfig.CloudColorCount);
            cloud.SetGameplayActive(_isSessionActive);
            cloud.SetSinkSpeed(_sinkSpeed);
            cloud.Activate(colorId, position);
            _activeClouds.Add(cloud);
            _activeCloudSet.Add(cloud);
            CloudSpawned?.Invoke(cloud);
        }

        private bool TryGetSpawnPosition(float radius, out Vector3 position)
        {
            float depth = CloudPlaneZ - worldCamera.transform.position.z;
            Vector3 leftTop = worldCamera.ViewportToWorldPoint(new Vector3(0f, 1f, depth));
            Vector3 rightTop = worldCamera.ViewportToWorldPoint(new Vector3(1f, 1f, depth));
            float leftEdge = Mathf.Min(leftTop.x, rightTop.x);
            float rightEdge = Mathf.Max(leftTop.x, rightTop.x);
            float minimumX = leftEdge + radius;
            float maximumX = rightEdge - radius;
            Vector3 topCenter = worldCamera.ViewportToWorldPoint(new Vector3(0.5f, 1f, depth));
            float y = topCenter.y - radius;

            for (int attempt = 0; attempt < config.SpawnPositionAttempts; attempt++)
            {
                float x = maximumX >= minimumX
                    ? Random.Range(minimumX, maximumX)
                    : (leftEdge + rightEdge) * 0.5f;
                Vector3 candidate = new(x, y, CloudPlaneZ);
                if (HasCloudOverlap(candidate, radius))
                {
                    continue;
                }

                position = candidate;
                return true;
            }

            position = Vector3.zero;
            return false;
        }

        private void RecycleCloudsBelowFlightLine()
        {
            for (int index = _activeClouds.Count - 1; index >= 0; index--)
            {
                Cloud cloud = _activeClouds[index];
                Vector3 cloudPosition = cloud.transform.position;
                Vector3 lowerEdgePosition = cloudPosition - Vector3.up * cloud.WorldRadius;
                float lowerEdgeViewportY = worldCamera.WorldToViewportPoint(lowerEdgePosition).y;
                if (!FlightLineRules.HasCrossed(lowerEdgeViewportY, config.FlightLineViewportY))
                {
                    continue;
                }

                float depth = CloudPlaneZ - worldCamera.transform.position.z;
                float flightLineY = worldCamera.ViewportToWorldPoint(
                    new Vector3(0.5f, config.FlightLineViewportY, depth)).y;
                FlightLineCrossed?.Invoke(cloud.Tier, new Vector2(cloudPosition.x, flightLineY));
                ReturnCloud(cloud);
            }
        }

        private void HandleCloudsTouched(Cloud firstCloud, Cloud secondCloud)
        {
            if (!_isSessionActive || !_activeCloudSet.Contains(firstCloud) || !_activeCloudSet.Contains(secondCloud))
            {
                return;
            }

            if (!MergeRules.TryMerge(
                    firstCloud.ColorId,
                    firstCloud.Tier,
                    firstCloud.IsCharged,
                    secondCloud.ColorId,
                    secondCloud.Tier,
                    secondCloud.IsCharged,
                    config.StormThreshold,
                    out int resultTier,
                    out bool isStorm))
            {
                return;
            }

            Vector2 firstPosition = firstCloud.transform.position;
            Vector2 secondPosition = secondCloud.transform.position;
            Vector2 mergePosition = (firstPosition + secondPosition) * 0.5f;
            Color mergeColor = config.GetCloudColor(firstCloud.ColorId);

            if (isStorm)
            {
                ReturnCloud(firstCloud);
                ReturnCloud(secondCloud);
                _pendingStormPositions.Enqueue(mergePosition);
                StormVfxRequested?.Invoke(resultTier, mergePosition, mergeColor);
                StormTriggered?.Invoke(mergePosition);
                StormScored?.Invoke(resultTier, mergePosition);
                return;
            }

            float mergedChargeRemaining = CloudChargeRules.GetMergedRemaining(
                firstCloud.ChargeRemainingSeconds,
                secondCloud.ChargeRemainingSeconds);
            Vector2 averageVelocity = (firstCloud.Velocity + secondCloud.Velocity) * 0.5f;
            firstCloud.SetMergedState(resultTier, mergePosition, averageVelocity, mergedChargeRemaining);
            ReturnCloud(secondCloud);
            MergeVfxRequested?.Invoke(resultTier, mergePosition, mergeColor);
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

        private void SetActiveCloudsGameplay(bool isActive)
        {
            for (int index = 0; index < _activeClouds.Count; index++)
            {
                _activeClouds[index].SetGameplayActive(isActive);
            }
        }

        private bool HasCloudOverlap(Vector3 position, float radius)
        {
            for (int index = 0; index < _activeClouds.Count; index++)
            {
                Cloud cloud = _activeClouds[index];
                Vector3 cloudPosition = cloud.transform.position;
                if (CloudSpawnRules.Overlaps(
                        position.x,
                        position.y,
                        radius,
                        cloudPosition.x,
                        cloudPosition.y,
                        cloud.ColliderWorldRadius))
                {
                    return true;
                }
            }

            return false;
        }

        private void CreateChargeGlowSprite()
        {
            int textureSize = config.ChargedGlowTextureSize;
            _chargeGlowTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color[] pixels = new Color[textureSize * textureSize];
            for (int y = 0; y < textureSize; y++)
            {
                float normalizedY = y / (float)(textureSize - 1) * 2f - 1f;
                for (int x = 0; x < textureSize; x++)
                {
                    float normalizedX = x / (float)(textureSize - 1) * 2f - 1f;
                    float distance = Mathf.Sqrt(normalizedX * normalizedX + normalizedY * normalizedY);
                    float alpha = Mathf.Clamp01(1f - distance);
                    pixels[y * textureSize + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            _chargeGlowTexture.SetPixels(pixels);
            _chargeGlowTexture.Apply();
            _chargeGlowSprite = Sprite.Create(
                _chargeGlowTexture,
                new Rect(0f, 0f, textureSize, textureSize),
                new Vector2(0.5f, 0.5f),
                textureSize);
        }

        private void OnDestroy()
        {
            if (_chargeGlowSprite != null)
            {
                Destroy(_chargeGlowSprite);
            }

            if (_chargeGlowTexture != null)
            {
                Destroy(_chargeGlowTexture);
            }
        }
    }
}