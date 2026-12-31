using System;
using System.Collections;
using Cloudburst.Core;
using UnityEngine;

namespace Cloudburst.Gameplay
{
    [RequireComponent(typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class Cloud : MonoBehaviour
    {
        [SerializeField] private int colorId;
        [SerializeField] private int tier = GameConfig.FirstCloudTier;

        private GameConfig _config;
        private SpriteRenderer _spriteRenderer;
        private SpriteRenderer _chargeGlowRenderer;
        private Rigidbody2D _rigidbody;
        private CircleCollider2D _circleCollider;
        private float _spriteBaseRadius;
        private float _chargeRemaining;
        private float _sinkSpeed;
        private bool _isGameplayActive;
        private Coroutine _popAnimation;

        public int ColorId => colorId;
        public int Tier => tier;
        public bool IsCharged => CloudChargeRules.IsCharged(_chargeRemaining);
        public float ChargeRemainingSeconds => _chargeRemaining;
        public Vector2 Velocity => _rigidbody != null ? _rigidbody.linearVelocity : Vector2.zero;
        public float WorldRadius => _config != null ? _config.GetCloudRadius(tier) : 0f;
        public float ColliderWorldRadius => _circleCollider != null ? _circleCollider.bounds.extents.x : WorldRadius;

        public event Action<Cloud, Cloud> CloudsTouched;

        private void Awake()
        {
            CacheComponents();
        }

        public bool Initialize(GameConfig config, Sprite chargeGlowSprite)
        {
            CacheComponents();

            if (config == null || !config.HasAllCloudTierSprites || chargeGlowSprite == null)
            {
                return false;
            }

            for (int cloudTier = GameConfig.FirstCloudTier;
                 cloudTier < GameConfig.FirstCloudTier + GameConfig.CloudTierCount;
                 cloudTier++)
            {
                Sprite tierSprite = config.GetCloudTierSprite(cloudTier);
                if (tierSprite == null || tierSprite.bounds.extents.x <= 0f)
                {
                    return false;
                }
            }

            _config = config;
            _spriteRenderer.enabled = false;
            ConfigureChargeGlow(chargeGlowSprite);
            _rigidbody.gravityScale = 0f;
            _rigidbody.linearDamping = _config.LinearDrag;
            _rigidbody.simulated = false;
            _sinkSpeed = _config.SinkSpeedStart;
            _isGameplayActive = false;
            return true;
        }

        public void Activate(int newColorId, Vector3 position)
        {
            StopPopAnimation();
            _chargeRemaining = 0f;
            colorId = newColorId;
            tier = GameConfig.FirstCloudTier;

            transform.SetPositionAndRotation(position, Quaternion.identity);
            UpdateAppearance();
            UpdateChargeGlow();
            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.angularVelocity = 0f;
            _rigidbody.linearDamping = _config.LinearDrag;
            _rigidbody.simulated = _isGameplayActive;
            gameObject.SetActive(true);
        }

        public void SetGameplayActive(bool isActive)
        {
            _isGameplayActive = isActive;
            _rigidbody.simulated = isActive && gameObject.activeSelf;
        }

        public void SetSinkSpeed(float sinkSpeed)
        {
            _sinkSpeed = Mathf.Max(sinkSpeed, 0f);
        }

        public void Deactivate()
        {
            StopPopAnimation();
            _chargeRemaining = 0f;
            UpdateChargeGlow();
            _isGameplayActive = false;
            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.angularVelocity = 0f;
            _rigidbody.simulated = false;
            gameObject.SetActive(false);
        }

        public void SetMergedState(int newTier, Vector2 position, Vector2 velocity, float chargeRemaining)
        {
            StopPopAnimation();
            tier = newTier;
            _chargeRemaining = CloudChargeRules.GetMergedRemaining(_chargeRemaining, chargeRemaining);

            Vector3 mergedPosition = transform.position;
            mergedPosition.x = position.x;
            mergedPosition.y = position.y;
            transform.position = mergedPosition;

            UpdateAppearance();
            UpdateChargeGlow();
            _rigidbody.linearVelocity = velocity;
            PlayPopAnimation();
        }

        public void ApplyWind(Vector2 force)
        {
            if (force.sqrMagnitude > 0f && _config != null)
            {
                _chargeRemaining = CloudChargeRules.Refresh(_config.ChargeDuration);
                UpdateChargeGlow();
            }

            _rigidbody.AddForce(force, ForceMode2D.Force);
        }

        public void ApplyImpulse(Vector2 impulse)
        {
            _rigidbody.AddForce(impulse, ForceMode2D.Impulse);
        }

        public void ApplyScreenBounds(float leftEdge, float rightEdge, float topEdge, float bounce)
        {
            if (_config == null || !_isGameplayActive)
            {
                return;
            }

            Vector2 position = _rigidbody.position;
            Vector2 velocity = _rigidbody.linearVelocity;
            CloudMotionRules.ApplyScreenBounds(
                position.x,
                position.y,
                velocity.x,
                velocity.y,
                WorldRadius,
                leftEdge,
                rightEdge,
                topEdge,
                bounce,
                out float adjustedPositionX,
                out float adjustedPositionY,
                out float adjustedVelocityX,
                out float adjustedVelocityY);

            _rigidbody.position = new Vector2(adjustedPositionX, adjustedPositionY);
            _rigidbody.linearVelocity = new Vector2(adjustedVelocityX, adjustedVelocityY);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            HandleCloudCollision(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            HandleCloudCollision(collision);
        }

        private void HandleCloudCollision(Collision2D collision)
        {
            Cloud otherCloud = collision.collider.GetComponent<Cloud>();
            if (otherCloud == null || GetInstanceID() >= otherCloud.GetInstanceID() ||
                colorId != otherCloud.colorId || (!IsCharged && !otherCloud.IsCharged))
            {
                return;
            }

            CloudsTouched?.Invoke(this, otherCloud);
        }

        private void FixedUpdate()
        {
            if (_config == null || !_isGameplayActive)
            {
                return;
            }

            if (_config.SinkVelocityResponse > 0f)
            {
                float sinkAcceleration = CloudMotionRules.GetSinkAcceleration(
                    _rigidbody.linearVelocity.y,
                    _sinkSpeed,
                    _config.SinkVelocityResponse);
                _rigidbody.AddForce(Vector2.up * (sinkAcceleration * _rigidbody.mass), ForceMode2D.Force);
            }

            float speedMultiplier = CloudMotionRules.GetSpeedClampMultiplier(
                _rigidbody.linearVelocity.magnitude,
                _config.MaxCloudSpeed);
            if (speedMultiplier < 1f)
            {
                _rigidbody.linearVelocity *= speedMultiplier;
            }
        }

        private void Update()
        {
            if (_config == null || !IsCharged)
            {
                return;
            }

            _chargeRemaining = CloudChargeRules.Tick(_chargeRemaining, Time.deltaTime);
            UpdateChargeGlow();
        }

        private void CacheComponents()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _rigidbody = GetComponent<Rigidbody2D>();
            _circleCollider = GetComponent<CircleCollider2D>();
        }

        private void UpdateAppearance()
        {
            Sprite cloudSprite = _config.GetCloudTierSprite(tier);
            if (cloudSprite == null || cloudSprite.bounds.extents.x <= 0f)
            {
                _spriteRenderer.enabled = false;
                return;
            }

            _spriteRenderer.sprite = cloudSprite;
            _spriteRenderer.color = _config.GetCloudColor(colorId);
            _spriteRenderer.enabled = true;
            _spriteBaseRadius = cloudSprite.bounds.extents.x;
            _circleCollider.radius = _spriteBaseRadius;
            transform.localScale = Vector3.one * (WorldRadius / _spriteBaseRadius);

            float glowScale = _spriteBaseRadius * _config.ChargedGlowScale / _chargeGlowRenderer.sprite.bounds.extents.x;
            _chargeGlowRenderer.transform.localScale = Vector3.one * glowScale;
        }

        private void ConfigureChargeGlow(Sprite chargeGlowSprite)
        {
            if (_chargeGlowRenderer == null)
            {
                GameObject glowObject = new("Charge Glow");
                glowObject.transform.SetParent(transform, false);
                _chargeGlowRenderer = glowObject.AddComponent<SpriteRenderer>();
            }

            _chargeGlowRenderer.sprite = chargeGlowSprite;
            _chargeGlowRenderer.sortingLayerID = _spriteRenderer.sortingLayerID;
            _chargeGlowRenderer.sortingOrder = _spriteRenderer.sortingOrder - 1;
            _chargeGlowRenderer.enabled = false;
        }

        private void UpdateChargeGlow()
        {
            if (_chargeGlowRenderer == null || _config == null)
            {
                return;
            }

            float alpha = _config.ChargeDuration > 0f
                ? Mathf.Clamp01(_chargeRemaining / _config.ChargeDuration) * _config.ChargedGlowAlpha
                : 0f;
            _chargeGlowRenderer.color = new Color(1f, 1f, 1f, alpha);
            _chargeGlowRenderer.enabled = alpha > 0f;
        }

        private void PlayPopAnimation()
        {
            if (_config.PopDuration <= 0f || _config.PopScale <= 1f)
            {
                return;
            }

            _popAnimation = StartCoroutine(AnimatePop(transform.localScale));
        }

        private IEnumerator AnimatePop(Vector3 targetScale)
        {
            float duration = _config.PopDuration;
            Vector3 startScale = targetScale * _config.PopScale;
            transform.localScale = startScale;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                transform.localScale = Vector3.Lerp(startScale, targetScale, progress);
                yield return null;
            }

            transform.localScale = targetScale;
            _popAnimation = null;
        }

        private void StopPopAnimation()
        {
            if (_popAnimation == null)
            {
                return;
            }

            StopCoroutine(_popAnimation);
            _popAnimation = null;
        }
    }
}