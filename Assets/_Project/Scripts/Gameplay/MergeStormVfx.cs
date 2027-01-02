using Cloudburst.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Cloudburst.Gameplay
{
    public sealed class MergeStormVfx : MonoBehaviour
    {
        [SerializeField] private CloudSpawner cloudSpawner;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private Camera worldCamera;

        private ParticleSystem[] _particlePool;
        private bool[] _particleInUse;
        private Vector3[] _lightningPoints;
        private LineRenderer _lightningLine;
        private GameConfig _config;
        private float _lightningTimeRemaining;
        private float _lightningFlickerTimer;
        private bool _lightningActive;

        private void Awake()
        {
            if (cloudSpawner == null || cloudSpawner.Config == null || gameManager == null || worldCamera == null)
            {
                Debug.LogError("MergeStormVfx requires a CloudSpawner, GameManager, and world camera.", this);
                enabled = false;
                return;
            }

            _config = cloudSpawner.Config;
            if (_config.FeedbackParticleMaterial == null || _config.LightningMaterial == null)
            {
                Debug.LogError("GameConfig requires particle and lightning materials for MergeStormVfx.", this);
                enabled = false;
                return;
            }

            CreateParticlePool();
            CreateLightningLine();
        }

        private void OnEnable()
        {
            if (cloudSpawner == null)
            {
                return;
            }

            cloudSpawner.MergeVfxRequested += OnMergeVfxRequested;
            cloudSpawner.StormVfxRequested += OnStormVfxRequested;
            cloudSpawner.SessionReset += StopAllEffects;
            gameManager.LightningTargetHit += OnLightningTargetHit;
        }

        private void OnDisable()
        {
            if (cloudSpawner != null)
            {
                cloudSpawner.MergeVfxRequested -= OnMergeVfxRequested;
                cloudSpawner.StormVfxRequested -= OnStormVfxRequested;
                cloudSpawner.SessionReset -= StopAllEffects;
            }

            if (gameManager != null)
            {
                gameManager.LightningTargetHit -= OnLightningTargetHit;
            }

            StopAllEffects();
        }

        private void Update()
        {
            ReleaseFinishedParticles();
            UpdateLightning();
        }

        private void OnMergeVfxRequested(int tier, Vector2 position, Color color)
        {
            PlayParticleBurst(tier, position, color, false);
        }

        private void OnStormVfxRequested(int tier, Vector2 position, Color color)
        {
            PlayParticleBurst(tier, position, color, true);
            StartLightning(position);
        }

        private void OnLightningTargetHit(Vector2 position, bool isDemo)
        {
            PlayParticleBurst(
                _config.LightningTargetBurstParticleCount,
                _config.LightningTargetBurstParticleSize,
                position,
                _config.StormLightningColor);
        }

        private void CreateParticlePool()
        {
            int poolSize = _config.FeedbackParticlePoolSize;
            _particlePool = new ParticleSystem[poolSize];
            _particleInUse = new bool[poolSize];

            int maximumTier = GameConfig.CloudTierCount * 2;
            int maximumTierCount = Mathf.Max(
                _config.GetMergeParticleCount(maximumTier) + _config.StormParticleBonusCount,
                _config.LightningTargetBurstParticleCount);
            for (int index = 0; index < poolSize; index++)
            {
                GameObject particleObject = new($"Pooled Feedback Burst {index}");
                particleObject.transform.SetParent(transform, false);

                ParticleSystem particleSystem = particleObject.AddComponent<ParticleSystem>();
                particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ParticleSystem.MainModule main = particleSystem.main;
                main.loop = false;
                main.playOnAwake = false;
                main.duration = _config.FeedbackParticleLifetime;
                main.startLifetime = _config.FeedbackParticleLifetime;
                main.startSpeed = _config.FeedbackParticleSpeed;
                main.startSize = _config.MergeParticleBaseSize;
                main.maxParticles = Mathf.Max(maximumTierCount, 1);
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                ParticleSystem.EmissionModule emission = particleSystem.emission;
                emission.enabled = false;

                ParticleSystemRenderer particleRenderer = particleObject.GetComponent<ParticleSystemRenderer>();
                particleRenderer.sharedMaterial = _config.FeedbackParticleMaterial;
                particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;

                particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                particleObject.SetActive(false);
                _particlePool[index] = particleSystem;
            }
        }

        private void CreateLightningLine()
        {
            GameObject lineObject = new("Pooled Storm Lightning");
            lineObject.transform.SetParent(transform, false);
            _lightningLine = lineObject.AddComponent<LineRenderer>();
            _lightningLine.useWorldSpace = true;
            _lightningLine.alignment = LineAlignment.View;
            _lightningLine.textureMode = LineTextureMode.Stretch;
            _lightningLine.sharedMaterial = _config.LightningMaterial;
            _lightningLine.startWidth = _config.LightningWidth;
            _lightningLine.endWidth = _config.LightningWidth;
            _lightningLine.startColor = _config.StormLightningColor;
            _lightningLine.endColor = _config.StormLightningColor;
            _lightningLine.sortingOrder = _config.LightningSortingOrder;
            _lightningLine.positionCount = _config.LightningSegmentCount + 1;
            _lightningLine.enabled = false;
            _lightningPoints = new Vector3[_config.LightningSegmentCount + 1];
        }

        private void PlayParticleBurst(int tier, Vector2 position, Color color, bool isStorm)
        {
            int particleCount = _config.GetMergeParticleCount(tier);
            float particleSize = _config.GetMergeParticleSize(tier);
            if (isStorm)
            {
                particleCount += _config.StormParticleBonusCount;
                particleSize += _config.StormParticleBonusSize;
            }

            PlayParticleBurst(particleCount, particleSize, position, color);
        }

        private void PlayParticleBurst(int particleCount, float particleSize, Vector2 position, Color color)
        {
            int particleIndex = FindAvailableParticleSystem();
            if (particleIndex < 0)
            {
                return;
            }

            ParticleSystem particleSystem = _particlePool[particleIndex];
            ParticleSystem.MainModule main = particleSystem.main;

            main.startColor = color;
            main.startSize = particleSize;
            particleSystem.transform.position = new Vector3(position.x, position.y, cloudSpawner.CloudPlaneZ);
            particleSystem.gameObject.SetActive(true);
            particleSystem.Clear(true);
            particleSystem.Play(true);
            particleSystem.Emit(particleCount);
            _particleInUse[particleIndex] = true;
        }

        private int FindAvailableParticleSystem()
        {
            for (int index = 0; index < _particlePool.Length; index++)
            {
                if (!_particleInUse[index])
                {
                    return index;
                }
            }

            return -1;
        }

        private void ReleaseFinishedParticles()
        {
            for (int index = 0; index < _particlePool.Length; index++)
            {
                if (!_particleInUse[index] || _particlePool[index].IsAlive(true))
                {
                    continue;
                }

                _particlePool[index].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _particlePool[index].gameObject.SetActive(false);
                _particleInUse[index] = false;
            }
        }

        private void StartLightning(Vector2 stormPosition)
        {
            float depth = cloudSpawner.CloudPlaneZ - worldCamera.transform.position.z;
            Vector3 stormPoint = new(stormPosition.x, stormPosition.y, cloudSpawner.CloudPlaneZ);
            float viewportX = Mathf.Clamp01(worldCamera.WorldToViewportPoint(stormPoint).x);
            Vector3 topPoint = worldCamera.ViewportToWorldPoint(new Vector3(viewportX, 1f, depth));
            int segmentCount = _config.LightningSegmentCount;

            for (int index = 0; index <= segmentCount; index++)
            {
                float progress = index / (float)segmentCount;
                Vector3 point = Vector3.Lerp(topPoint, stormPoint, progress);
                if (index > 0 && index < segmentCount)
                {
                    float jitter = _config.LightningJitter;
                    point.x += Random.Range(-jitter, jitter);
                    point.y += Random.Range(-jitter, jitter);
                }

                _lightningPoints[index] = point;
            }

            _lightningLine.SetPositions(_lightningPoints);
            _lightningLine.startColor = _config.StormLightningColor;
            _lightningLine.endColor = _config.StormLightningColor;
            _lightningLine.enabled = _config.LightningDuration > 0f;
            _lightningTimeRemaining = _config.LightningDuration;
            _lightningFlickerTimer = 0f;
            _lightningActive = _config.LightningDuration > 0f;
        }

        private void UpdateLightning()
        {
            if (!_lightningActive)
            {
                return;
            }

            float deltaTime = Time.unscaledDeltaTime;
            _lightningTimeRemaining -= deltaTime;
            _lightningFlickerTimer += deltaTime;
            float flickerInterval = _config.LightningFlickerInterval;
            while (_lightningFlickerTimer >= flickerInterval)
            {
                _lightningFlickerTimer -= flickerInterval;
                _lightningLine.enabled = !_lightningLine.enabled;
            }

            if (_lightningTimeRemaining <= 0f)
            {
                _lightningLine.enabled = false;
                _lightningActive = false;
            }
        }

        private void StopAllEffects()
        {
            if (_particlePool != null)
            {
                for (int index = 0; index < _particlePool.Length; index++)
                {
                    if (_particlePool[index] == null)
                    {
                        continue;
                    }

                    _particlePool[index].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    _particlePool[index].gameObject.SetActive(false);
                    _particleInUse[index] = false;
                }
            }

            _lightningActive = false;
            if (_lightningLine != null)
            {
                _lightningLine.enabled = false;
            }
        }
    }
}