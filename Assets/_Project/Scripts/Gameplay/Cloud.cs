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
        private Rigidbody2D _rigidbody;
        private CircleCollider2D _circleCollider;
        private float _spriteBaseRadius;

        public int ColorId => colorId;
        public int Tier => tier;
        public float WorldRadius => _config != null ? _config.GetCloudRadius(tier) : 0f;

        private void Awake()
        {
            CacheComponents();
        }

        public bool Initialize(GameConfig config)
        {
            CacheComponents();

            if (config == null || _spriteRenderer.sprite == null)
            {
                return false;
            }

            _config = config;
            _spriteBaseRadius = Mathf.Max(_spriteRenderer.sprite.bounds.extents.x, _spriteRenderer.sprite.bounds.extents.y);
            if (_spriteBaseRadius <= 0f)
            {
                return false;
            }

            _circleCollider.radius = _spriteBaseRadius;
            _rigidbody.gravityScale = 0f;
            _rigidbody.linearDamping = _config.LinearDrag;
            _rigidbody.simulated = false;
            return true;
        }

        public void Activate(int newColorId, Vector3 position)
        {
            colorId = newColorId;
            tier = GameConfig.FirstCloudTier;

            transform.SetPositionAndRotation(position, Quaternion.identity);
            transform.localScale = Vector3.one * (WorldRadius / _spriteBaseRadius);
            _spriteRenderer.color = _config.GetCloudColor(colorId);
            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.angularVelocity = 0f;
            _rigidbody.linearDamping = _config.LinearDrag;
            _rigidbody.simulated = true;
            gameObject.SetActive(true);
        }

        public void Deactivate()
        {
            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.angularVelocity = 0f;
            _rigidbody.simulated = false;
            gameObject.SetActive(false);
        }

        public void ApplyWind(Vector2 force)
        {
            _rigidbody.AddForce(force, ForceMode2D.Force);
        }

        private void FixedUpdate()
        {
            if (_config == null || _config.SinkSpeed <= 0f)
            {
                return;
            }

            float sinkAcceleration = _config.SinkSpeed;
            if (_config.LinearDrag > 0f)
            {
                sinkAcceleration *= _config.LinearDrag;
            }

            _rigidbody.AddForce(Vector2.down * (sinkAcceleration * _rigidbody.mass), ForceMode2D.Force);
        }

        private void CacheComponents()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _rigidbody = GetComponent<Rigidbody2D>();
            _circleCollider = GetComponent<CircleCollider2D>();
        }
    }
}