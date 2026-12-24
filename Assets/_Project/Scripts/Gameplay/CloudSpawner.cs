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
        private float _spawnTimer;
        private bool _isReady;

        public event Action<Cloud> CloudSpawned;
        public event Action<Cloud> CloudReturned;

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

                _availableClouds.Push(cloud);
            }

            _isReady = true;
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

        private void SpawnCloud()
        {
            if (_availableClouds.Count == 0)
            {
                return;
            }

            Cloud cloud = _availableClouds.Pop();
            int colorId = Random.Range(0, GameConfig.CloudColorCount);
            cloud.Activate(colorId, GetSpawnPosition(cloud.WorldRadius));
            _activeClouds.Add(cloud);
            CloudSpawned?.Invoke(cloud);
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

                _activeClouds.RemoveAt(index);
                CloudReturned?.Invoke(cloud);
                cloud.Deactivate();
                _availableClouds.Push(cloud);
            }
        }
    }
}