using System.Collections.Generic;
using Cloudburst.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cloudburst.Gameplay
{
    public sealed class WindInput : MonoBehaviour
    {
        [SerializeField] private CloudSpawner cloudSpawner;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private LightningTargets lightningTargets;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private SpriteRenderer windRingRenderer;

        private readonly List<Cloud> _activeClouds = new();
        private Pointer _trackedPointer;
        private Vector2 _previousScreenPosition;
        private Vector2 _smoothedDragVelocity;
        private Vector2 _pendingWindPosition;
        private Vector2 _demoWindPosition;
        private Vector2 _demoWindDirection;
        private bool _demoWindActive;
        private bool _ignorePointerUntilRelease;
        private Sprite _windRingSprite;
        private Texture2D _windRingTexture;

        public bool IsDragging => _trackedPointer != null;
        public bool IsDemoWindActive => _demoWindActive;
        public float DragSpeed => _smoothedDragVelocity.magnitude;

        private void Awake()
        {
            if (cloudSpawner == null || cloudSpawner.Config == null || gameManager == null || lightningTargets == null ||
                worldCamera == null || windRingRenderer == null)
            {
                Debug.LogError("WindInput requires a CloudSpawner, GameManager, LightningTargets, camera, and wind ring SpriteRenderer.", this);
                enabled = false;
                return;
            }

            CreateWindRing();
        }

        private void OnEnable()
        {
            if (cloudSpawner == null)
            {
                return;
            }

            cloudSpawner.CloudSpawned += TrackCloud;
            cloudSpawner.CloudReturned += ForgetCloud;
            gameManager.StateChanged += OnSessionStateChanged;

            var existingClouds = cloudSpawner.ActiveClouds;
            for (int index = 0; index < existingClouds.Count; index++)
            {
                TrackCloud(existingClouds[index]);
            }

            OnSessionStateChanged(gameManager.State);
        }

        private void OnDisable()
        {
            if (cloudSpawner != null)
            {
                cloudSpawner.CloudSpawned -= TrackCloud;
                cloudSpawner.CloudReturned -= ForgetCloud;
            }

            if (gameManager != null)
            {
                gameManager.StateChanged -= OnSessionStateChanged;
            }

            _activeClouds.Clear();
            ResetPointerTracking();
            HideWindRing();
        }

        private void Update()
        {
            if (gameManager == null || !gameManager.IsPlaying)
            {
                ResetPointerTracking();
                if (!cloudSpawner.IsDemo || !_demoWindActive)
                {
                    HideWindRing();
                }

                return;
            }

            Pointer pointer = Pointer.current;
            bool isPressed = pointer != null && pointer.press.isPressed;
            if (_ignorePointerUntilRelease)
            {
                if (!isPressed)
                {
                    _ignorePointerUntilRelease = false;
                }

                ResetPointerTracking();
                HideWindRing();
                return;
            }

            if (!isPressed)
            {
                ResetPointerTracking();
                HideWindRing();
                return;
            }

            Vector2 screenPosition = pointer.position.ReadValue();
            if (pointer.press.wasPressedThisFrame && lightningTargets.TryHitTarget(screenPosition))
            {
                _ignorePointerUntilRelease = true;
                ResetPointerTracking();
                HideWindRing();
                return;
            }

            Vector3 currentWorld = ScreenToWorld(screenPosition);
            _pendingWindPosition = new Vector2(currentWorld.x, currentWorld.y);
            ShowWindRing(_pendingWindPosition);

            if (pointer != _trackedPointer)
            {
                _trackedPointer = pointer;
                _previousScreenPosition = screenPosition;
                _smoothedDragVelocity = Vector2.zero;
                return;
            }

            Vector2 screenDelta = screenPosition - _previousScreenPosition;
            _previousScreenPosition = screenPosition;
            Vector2 targetDragVelocity = Vector2.zero;
            if (screenDelta.sqrMagnitude > 0f && Time.deltaTime > 0f)
            {
                Vector2 previousScreenPosition = screenPosition - screenDelta;
                Vector3 previousWorld = ScreenToWorld(previousScreenPosition);

                Vector2 currentWorldPosition = new(currentWorld.x, currentWorld.y);
                Vector2 previousWorldPosition = new(previousWorld.x, previousWorld.y);
                Vector2 worldDelta = currentWorldPosition - previousWorldPosition;
                targetDragVelocity = worldDelta / Time.deltaTime;
                _pendingWindPosition = (currentWorldPosition + previousWorldPosition) * 0.5f;
            }

            GameConfig config = cloudSpawner.Config;
            float smoothing = WindRules.GetSmoothingFactor(config.WindSmoothingTime, Time.deltaTime);
            _smoothedDragVelocity = Vector2.Lerp(_smoothedDragVelocity, targetDragVelocity, smoothing);
        }

        private void FixedUpdate()
        {
            if (cloudSpawner.IsDemo && _demoWindActive)
            {
                GameConfig demoConfig = cloudSpawner.Config;
                float demoWindStrength = WindRules.GetStrength(
                    demoConfig.MaximumWindInputSpeed,
                    demoConfig.MaximumWindInputSpeed,
                    demoConfig.MinimumWindInputSpeed,
                    demoConfig.MinimumWindStrength,
                    demoConfig.WindStrength);
                ApplyWind(_demoWindPosition, _demoWindDirection, demoWindStrength, demoConfig.WindRadius);
                return;
            }

            if (gameManager == null || !gameManager.IsPlaying || _ignorePointerUntilRelease)
            {
                return;
            }

            GameConfig config = cloudSpawner.Config;
            float windStrength = WindRules.GetStrength(
                _smoothedDragVelocity.magnitude,
                config.MaximumWindInputSpeed,
                config.MinimumWindInputSpeed,
                config.MinimumWindStrength,
                config.WindStrength);
            if (windStrength <= 0f)
            {
                return;
            }

            ApplyWind(_pendingWindPosition, _smoothedDragVelocity.normalized, windStrength, config.WindRadius);
        }

        public void SetDemoWind(Vector2 worldPosition, Vector2 direction)
        {
            if (direction.sqrMagnitude <= 0f)
            {
                ClearDemoWind();
                return;
            }

            _demoWindPosition = worldPosition;
            _demoWindDirection = direction.normalized;
            _demoWindActive = true;
            ShowWindRing(_demoWindPosition);
        }

        public void ClearDemoWind()
        {
            _demoWindActive = false;
            _demoWindPosition = Vector2.zero;
            _demoWindDirection = Vector2.zero;
            if (gameManager == null || !gameManager.IsPlaying)
            {
                HideWindRing();
            }
        }

        private void ApplyWind(Vector2 windPosition, Vector2 direction, float windStrength, float windRadius)
        {
            if (windStrength <= 0f || windRadius <= 0f)
            {
                return;
            }

            for (int index = 0; index < _activeClouds.Count; index++)
            {
                Cloud cloud = _activeClouds[index];
                float distance = Vector2.Distance(cloud.transform.position, windPosition);
                float falloff = WindFalloff.Calculate(distance, windRadius);
                if (falloff <= 0f)
                {
                    continue;
                }

                cloud.ApplyWind(direction * (windStrength * falloff));
            }
        }

        private void TrackCloud(Cloud cloud)
        {
            if (!_activeClouds.Contains(cloud))
            {
                _activeClouds.Add(cloud);
            }
        }

        private void ForgetCloud(Cloud cloud)
        {
            _activeClouds.Remove(cloud);
        }

        private void ResetPointerTracking()
        {
            _trackedPointer = null;
            _previousScreenPosition = Vector2.zero;
            _smoothedDragVelocity = Vector2.zero;
            _pendingWindPosition = Vector2.zero;
        }

        private void OnSessionStateChanged(GameState state)
        {
            ResetPointerTracking();
            _demoWindActive = false;
            _demoWindPosition = Vector2.zero;
            _demoWindDirection = Vector2.zero;
            HideWindRing();

            Pointer pointer = Pointer.current;
            _ignorePointerUntilRelease = state == GameState.Playing && pointer != null &&
                                         (pointer.press.isPressed || pointer.press.wasPressedThisFrame ||
                                          pointer.press.wasReleasedThisFrame);
        }

        private Vector3 ScreenToWorld(Vector2 screenPosition)
        {
            float depth = cloudSpawner.CloudPlaneZ - worldCamera.transform.position.z;
            return worldCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, depth));
        }

        private void CreateWindRing()
        {
            int textureSize = cloudSpawner.Config.WindIndicatorTextureSize;
            _windRingTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false, true)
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

            _windRingTexture.SetPixels(pixels);
            _windRingTexture.Apply();
            _windRingSprite = Sprite.Create(
                _windRingTexture,
                new Rect(0f, 0f, textureSize, textureSize),
                new Vector2(0.5f, 0.5f),
                textureSize);

            windRingRenderer.sprite = _windRingSprite;
            windRingRenderer.color = new Color(1f, 1f, 1f, cloudSpawner.Config.WindIndicatorAlpha);
            windRingRenderer.sortingOrder = cloudSpawner.Config.WindIndicatorSortingOrder;
            windRingRenderer.enabled = false;
        }

        private void ShowWindRing(Vector2 worldPosition)
        {
            float windRadius = cloudSpawner.Config.WindRadius;
            windRingRenderer.transform.position = new Vector3(worldPosition.x, worldPosition.y, cloudSpawner.CloudPlaneZ);
            windRingRenderer.transform.localScale = Vector3.one * (windRadius * 2f);
            windRingRenderer.enabled = windRadius > 0f;
        }

        private void HideWindRing()
        {
            if (windRingRenderer != null)
            {
                windRingRenderer.enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (windRingRenderer != null)
            {
                windRingRenderer.sprite = null;
            }

            if (_windRingSprite != null)
            {
                Destroy(_windRingSprite);
            }

            if (_windRingTexture != null)
            {
                Destroy(_windRingTexture);
            }
        }
    }
}