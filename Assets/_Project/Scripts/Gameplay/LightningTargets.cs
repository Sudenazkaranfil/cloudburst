using Cloudburst.Core;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Cloudburst.Gameplay
{
    public sealed class LightningTargets : MonoBehaviour
    {
        [SerializeField] private CloudSpawner cloudSpawner;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private Camera worldCamera;

        private sealed class TargetEntry
        {
            public GameObject TargetObject;
            public SpriteRenderer TargetRenderer;
            public SpriteRenderer RingRenderer;
            public TextMeshPro TapLabel;
            public Material TapLabelMaterial;
            public Vector3 Position;
            public float SpawnedAt;
            public float DemoTapDelay;
            public bool IsActive;
            public bool IsDemo;
            public bool DemoWillTap;
            public bool DemoTapAttempted;
        }

        private GameConfig _config;
        private TargetEntry[] _targets;
        private Sprite _ringSprite;
        private Texture2D _ringTexture;

        private void Awake()
        {
            if (cloudSpawner == null || cloudSpawner.Config == null || gameManager == null || worldCamera == null)
            {
                Debug.LogError("LightningTargets requires a CloudSpawner, GameManager, and world camera.", this);
                enabled = false;
                return;
            }

            _config = cloudSpawner.Config;
            if (_config.LightningTargetSprite == null)
            {
                Debug.LogError("GameConfig requires a lightning target sprite.", this);
                enabled = false;
                return;
            }

            CreateRingSprite();
            CreateTargetPool();
        }

        private void OnEnable()
        {
            if (cloudSpawner == null || gameManager == null)
            {
                return;
            }

            cloudSpawner.StormTriggered += OnStormTriggered;
            cloudSpawner.SessionReset += ReturnAllTargets;
            gameManager.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            if (cloudSpawner != null)
            {
                cloudSpawner.StormTriggered -= OnStormTriggered;
                cloudSpawner.SessionReset -= ReturnAllTargets;
            }

            if (gameManager != null)
            {
                gameManager.StateChanged -= OnStateChanged;
            }

            ReturnAllTargets();
        }

        private void Update()
        {
            if (_targets == null)
            {
                return;
            }

            for (int index = 0; index < _targets.Length; index++)
            {
                TargetEntry target = _targets[index];
                if (!target.IsActive)
                {
                    continue;
                }

                float elapsed = Mathf.Max(Time.unscaledTime - target.SpawnedAt, 0f);
                if (elapsed >= _config.LightningTargetLifetime)
                {
                    ReturnTarget(target);
                    continue;
                }

                if (target.IsDemo && target.DemoWillTap && !target.DemoTapAttempted && elapsed >= target.DemoTapDelay)
                {
                    target.DemoTapAttempted = true;
                    HandleTargetHit(target, elapsed);
                    continue;
                }

                UpdateTargetVisuals(target, elapsed);
            }
        }

        public bool TryHitTarget(Vector2 screenPosition)
        {
            if (_targets == null || !gameManager.IsPlaying || cloudSpawner.IsDemo)
            {
                return false;
            }

            float depth = cloudSpawner.CloudPlaneZ - worldCamera.transform.position.z;
            Vector3 worldPosition = worldCamera.ScreenToWorldPoint(
                new Vector3(screenPosition.x, screenPosition.y, depth));
            float tapRadiusSquared = _config.LightningTargetTapRadius * _config.LightningTargetTapRadius;
            Vector2 tapPosition = new(worldPosition.x, worldPosition.y);

            for (int index = 0; index < _targets.Length; index++)
            {
                TargetEntry target = _targets[index];
                if (!target.IsActive || target.IsDemo)
                {
                    continue;
                }

                float elapsed = Time.unscaledTime - target.SpawnedAt;
                if (elapsed >= _config.LightningTargetLifetime)
                {
                    ReturnTarget(target);
                    continue;
                }

                Vector2 targetPosition = new(target.Position.x, target.Position.y);
                if ((tapPosition - targetPosition).sqrMagnitude > tapRadiusSquared)
                {
                    continue;
                }

                HandleTargetHit(target, Mathf.Max(elapsed, 0f));
                return true;
            }

            return false;
        }

        private void OnStormTriggered(Vector2 stormPosition)
        {
            bool isDemo = cloudSpawner.IsDemo;
            if (!isDemo && !gameManager.IsPlaying)
            {
                return;
            }

            int availableCount = GetAvailableTargetCount();
            if (availableCount == 0)
            {
                return;
            }

            int minimumCount = Mathf.Min(_config.LightningTargetMinimumCount, availableCount);
            int maximumCount = Mathf.Min(_config.LightningTargetMaximumCount, availableCount);
            int targetCount = Random.Range(minimumCount, maximumCount + 1);
            for (int index = 0; index < targetCount; index++)
            {
                TargetEntry target = FindAvailableTarget();
                if (target == null)
                {
                    break;
                }

                if (!TryFindTargetPosition(out Vector3 position))
                {
                    continue;
                }

                ActivateTarget(target, position, isDemo);
            }
        }

        private void ActivateTarget(TargetEntry target, Vector3 position, bool isDemo)
        {
            target.Position = position;
            target.SpawnedAt = Time.unscaledTime;
            target.IsDemo = isDemo;
            target.DemoWillTap = isDemo && Random.value < _config.DemoLightningTargetTapChance;
            target.DemoTapAttempted = false;
            target.DemoTapDelay = Random.Range(
                _config.DemoLightningTargetTapDelayMinimum,
                _config.DemoLightningTargetTapDelayMaximum);
            target.IsActive = true;
            target.TargetObject.transform.position = position;
            target.TargetObject.SetActive(true);
            UpdateTargetVisuals(target, 0f);
            gameManager.RegisterLightningTargetSpawned(isDemo);
        }

        private bool TryFindTargetPosition(out Vector3 position)
        {
            float minimumX = _config.LightningTargetMinimumViewportX;
            float maximumX = _config.LightningTargetMaximumViewportX;
            float minimumY = _config.LightningTargetMinimumViewportY;
            float maximumY = _config.LightningTargetMaximumViewportY;
            if (minimumX > maximumX || minimumY > maximumY)
            {
                position = Vector3.zero;
                return false;
            }

            float depth = cloudSpawner.CloudPlaneZ - worldCamera.transform.position.z;
            for (int attempt = 0; attempt < _config.LightningTargetPlacementAttempts; attempt++)
            {
                float viewportX = Random.Range(minimumX, maximumX);
                float viewportY = Random.Range(minimumY, maximumY);
                if (!LightningTargetRules.IsInsideSafeArea(
                        viewportX,
                        viewportY,
                        minimumX,
                        maximumX,
                        minimumY,
                        maximumY))
                {
                    continue;
                }

                Vector3 candidate = worldCamera.ViewportToWorldPoint(new Vector3(viewportX, viewportY, depth));
                if (!IsSeparatedFromClouds(candidate) || !IsSeparatedFromTargets(candidate))
                {
                    continue;
                }

                position = new Vector3(candidate.x, candidate.y, cloudSpawner.CloudPlaneZ);
                return true;
            }

            position = Vector3.zero;
            return false;
        }

        private bool IsSeparatedFromClouds(Vector3 position)
        {
            var activeClouds = cloudSpawner.ActiveClouds;
            for (int index = 0; index < activeClouds.Count; index++)
            {
                Cloud cloud = activeClouds[index];
                Vector3 cloudPosition = cloud.transform.position;
                float minimumDistance = cloud.ColliderWorldRadius +
                                        _config.LightningTargetTapRadius +
                                        _config.LightningTargetCloudClearance;
                if (!LightningTargetRules.IsSeparated(
                        position.x,
                        position.y,
                        cloudPosition.x,
                        cloudPosition.y,
                        minimumDistance))
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsSeparatedFromTargets(Vector3 position)
        {
            for (int index = 0; index < _targets.Length; index++)
            {
                TargetEntry target = _targets[index];
                if (!target.IsActive)
                {
                    continue;
                }

                if (!LightningTargetRules.IsSeparated(
                        position.x,
                        position.y,
                        target.Position.x,
                        target.Position.y,
                        _config.LightningTargetMinimumSeparation))
                {
                    return false;
                }
            }

            return true;
        }

        private void UpdateTargetVisuals(TargetEntry target, float elapsed)
        {
            float lifetime = _config.LightningTargetLifetime;
            float remaining = Mathf.Clamp01(1f - elapsed / lifetime);
            float fadeDuration = _config.LightningTargetFadeDuration;
            float alpha = 1f;
            if (fadeDuration > 0f)
            {
                float fadeStart = lifetime - fadeDuration;
                if (elapsed > fadeStart)
                {
                    alpha = Mathf.Clamp01(1f - (elapsed - fadeStart) / fadeDuration);
                }
            }

            Color targetColor = Color.white;
            targetColor.a = alpha;
            target.TargetRenderer.color = targetColor;

            Color ringColor = _config.LightningTargetRingColor;
            ringColor.a *= alpha;
            target.RingRenderer.color = ringColor;
            float ringDiameter = _config.LightningTargetRingRadius * 2f * remaining;
            target.RingRenderer.transform.localScale = Vector3.one * ringDiameter;

            float bounceOffset = LightningTargetRules.GetBounceOffset(
                elapsed,
                _config.LightningTargetPromptBounceAmplitude,
                _config.LightningTargetPromptBouncePeriod);
            target.TapLabel.transform.localPosition = Vector3.up *
                (_config.LightningTargetPromptVerticalOffset + bounceOffset);
            Color tapLabelColor = _config.LightningTargetPromptColor;
            tapLabelColor.a *= alpha;
            target.TapLabel.color = tapLabelColor;
        }

        private void HandleTargetHit(TargetEntry target, float elapsed)
        {
            Vector2 position = new(target.Position.x, target.Position.y);
            bool isDemo = target.IsDemo;
            ReturnTarget(target);
            gameManager.HandleLightningTargetHit(position, elapsed, isDemo);
        }

        private int GetAvailableTargetCount()
        {
            int count = 0;
            for (int index = 0; index < _targets.Length; index++)
            {
                if (!_targets[index].IsActive)
                {
                    count++;
                }
            }

            return count;
        }

        private TargetEntry FindAvailableTarget()
        {
            for (int index = 0; index < _targets.Length; index++)
            {
                if (!_targets[index].IsActive)
                {
                    return _targets[index];
                }
            }

            return null;
        }

        private void ReturnTarget(TargetEntry target)
        {
            target.IsActive = false;
            target.IsDemo = false;
            target.TargetObject.SetActive(false);
        }

        private void ReturnAllTargets()
        {
            if (_targets == null)
            {
                return;
            }

            for (int index = 0; index < _targets.Length; index++)
            {
                ReturnTarget(_targets[index]);
            }
        }

        private void OnStateChanged(GameState state)
        {
            if (state == GameState.GameOver)
            {
                ReturnAllTargets();
            }
        }

        private void CreateTargetPool()
        {
            _targets = new TargetEntry[_config.PooledLightningTargetCount];
            for (int index = 0; index < _targets.Length; index++)
            {
                GameObject targetObject = new($"Pooled Lightning Target {index}");
                targetObject.transform.SetParent(transform, false);

                GameObject boltObject = new("Lightning Bolt");
                boltObject.transform.SetParent(targetObject.transform, false);
                SpriteRenderer targetRenderer = boltObject.AddComponent<SpriteRenderer>();
                targetRenderer.sprite = _config.LightningTargetSprite;
                targetRenderer.sortingOrder = _config.LightningTargetSortingOrder;
                boltObject.transform.localScale = Vector3.one * _config.LightningTargetSpriteScale;

                GameObject ringObject = new("Lightning Countdown Ring");
                ringObject.transform.SetParent(targetObject.transform, false);
                SpriteRenderer ringRenderer = ringObject.AddComponent<SpriteRenderer>();
                ringRenderer.sprite = _ringSprite;
                ringRenderer.sortingOrder = _config.LightningTargetRingSortingOrder;

                GameObject tapLabelObject = new("Lightning Target TAP Label");
                tapLabelObject.transform.SetParent(targetObject.transform, false);
                TextMeshPro tapLabel = tapLabelObject.AddComponent<TextMeshPro>();
                tapLabel.font = TMP_Settings.defaultFontAsset;
                tapLabel.text = "TAP!";
                tapLabel.fontSize = _config.LightningTargetPromptFontSize;
                tapLabel.fontStyle = FontStyles.Bold;
                tapLabel.alignment = TextAlignmentOptions.Center;
                tapLabel.textWrappingMode = TextWrappingModes.NoWrap;
                tapLabel.sortingOrder = _config.LightningTargetPromptSortingOrder;
                tapLabel.color = _config.LightningTargetPromptColor;
                tapLabel.transform.localPosition = Vector3.up * _config.LightningTargetPromptVerticalOffset;

                Material tapLabelMaterial = null;
                if (tapLabel.fontSharedMaterial != null)
                {
                    tapLabelMaterial = new Material(tapLabel.fontSharedMaterial)
                    {
                        name = $"Lightning Target TAP Material {index}"
                    };
                    tapLabelMaterial.SetColor(ShaderUtilities.ID_OutlineColor,
                        _config.LightningTargetPromptOutlineColor);
                    tapLabelMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth,
                        _config.LightningTargetPromptOutlineWidth);
                    tapLabel.fontSharedMaterial = tapLabelMaterial;
                }

                targetObject.SetActive(false);
                _targets[index] = new TargetEntry
                {
                    TargetObject = targetObject,
                    TargetRenderer = targetRenderer,
                    RingRenderer = ringRenderer,
                    TapLabel = tapLabel,
                    TapLabelMaterial = tapLabelMaterial
                };
            }
        }

        private void CreateRingSprite()
        {
            int textureSize = _config.LightningTargetRingTextureSize;
            _ringTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color[] pixels = new Color[textureSize * textureSize];
            float innerRadius = 1f - _config.LightningTargetRingThickness;
            for (int y = 0; y < textureSize; y++)
            {
                float normalizedY = y / (float)(textureSize - 1) * 2f - 1f;
                for (int x = 0; x < textureSize; x++)
                {
                    float normalizedX = x / (float)(textureSize - 1) * 2f - 1f;
                    float distance = Mathf.Sqrt(normalizedX * normalizedX + normalizedY * normalizedY);
                    float outerAlpha = Mathf.Clamp01((1f - distance) * textureSize);
                    float innerAlpha = Mathf.Clamp01((distance - innerRadius) * textureSize);
                    pixels[y * textureSize + x] = new Color(1f, 1f, 1f, Mathf.Min(outerAlpha, innerAlpha));
                }
            }

            _ringTexture.SetPixels(pixels);
            _ringTexture.Apply();
            _ringSprite = Sprite.Create(
                _ringTexture,
                new Rect(0f, 0f, textureSize, textureSize),
                new Vector2(0.5f, 0.5f),
                textureSize);
        }

        private void OnDestroy()
        {
            if (_targets != null)
            {
                for (int index = 0; index < _targets.Length; index++)
                {
                    Material tapLabelMaterial = _targets[index].TapLabelMaterial;
                    if (tapLabelMaterial == null)
                    {
                        continue;
                    }

                    if (Application.isPlaying)
                    {
                        Destroy(tapLabelMaterial);
                    }
                    else
                    {
                        DestroyImmediate(tapLabelMaterial);
                    }
                }
            }

            if (_ringSprite != null)
            {
                Destroy(_ringSprite);
            }

            if (_ringTexture != null)
            {
                Destroy(_ringTexture);
            }
        }
    }
}