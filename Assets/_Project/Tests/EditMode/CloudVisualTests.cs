using System.Reflection;
using Cloudburst.Core;
using Cloudburst.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Cloudburst.Tests
{
    public sealed class CloudVisualTests
    {
        private GameConfig _config;
        private Sprite[] _tierSprites;
        private Texture2D[] _tierTextures;
        private Sprite _chargeGlowSprite;
        private Texture2D _chargeGlowTexture;
        private GameObject _cloudObject;
        private Cloud _cloud;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<GameConfig>();
            _tierTextures = new Texture2D[GameConfig.CloudTierCount];
            _tierSprites = new Sprite[GameConfig.CloudTierCount];
            int[] spriteWidths = { 200, 120, 300 };
            int[] spriteHeights = { 120, 240, 180 };

            for (int index = 0; index < GameConfig.CloudTierCount; index++)
            {
                _tierSprites[index] = CreateSprite(spriteWidths[index], spriteHeights[index], out _tierTextures[index]);
            }

            _chargeGlowSprite = CreateSprite(100, 100, out _chargeGlowTexture);
            SetPrivateField(_config, "tierSprites", _tierSprites);
            SetPrivateField(_config, "popDuration", 0f);

            _cloudObject = new GameObject("Test Cloud");
            _cloudObject.AddComponent<SpriteRenderer>();
            _cloudObject.AddComponent<Rigidbody2D>();
            _cloudObject.AddComponent<CircleCollider2D>();
            _cloud = _cloudObject.AddComponent<Cloud>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_cloudObject != null)
            {
                Object.DestroyImmediate(_cloudObject);
            }

            if (_chargeGlowSprite != null)
            {
                Object.DestroyImmediate(_chargeGlowSprite);
            }

            if (_chargeGlowTexture != null)
            {
                Object.DestroyImmediate(_chargeGlowTexture);
            }

            if (_tierSprites != null)
            {
                foreach (Sprite sprite in _tierSprites)
                {
                    if (sprite != null)
                    {
                        Object.DestroyImmediate(sprite);
                    }
                }
            }

            if (_tierTextures != null)
            {
                foreach (Texture2D texture in _tierTextures)
                {
                    if (texture != null)
                    {
                        Object.DestroyImmediate(texture);
                    }
                }
            }

            if (_config != null)
            {
                Object.DestroyImmediate(_config);
            }
        }

        [Test]
        public void Activate_UsesConfiguredSpriteAndTint_AndMatchesColliderDiameter()
        {
            Assert.That(_cloud.Initialize(_config, _chargeGlowSprite), Is.True);

            _cloud.Activate(1, Vector3.zero);

            SpriteRenderer cloudRenderer = _cloud.GetComponent<SpriteRenderer>();
            CircleCollider2D collider = _cloud.GetComponent<CircleCollider2D>();
            Assert.That(cloudRenderer.sprite, Is.SameAs(_tierSprites[0]));
            Assert.That(cloudRenderer.color, Is.EqualTo(_config.GetCloudColor(1)));
            AssertSpriteWidthMatchesCollider(cloudRenderer, collider);
            Assert.That(_cloud.transform.localScale.x * collider.radius,
                Is.EqualTo(_config.GetCloudRadius(GameConfig.FirstCloudTier)).Within(0.0001f));
        }

        [Test]
        public void SetMergedState_ChangesSpriteAndCollider_AndKeepsChargedGlow()
        {
            Assert.That(_cloud.Initialize(_config, _chargeGlowSprite), Is.True);
            _cloud.Activate(2, Vector3.zero);

            _cloud.SetMergedState(3, Vector2.zero, Vector2.zero, _config.ChargeDuration / 2f);

            SpriteRenderer cloudRenderer = _cloud.GetComponent<SpriteRenderer>();
            CircleCollider2D collider = _cloud.GetComponent<CircleCollider2D>();
            Assert.That(cloudRenderer.sprite, Is.SameAs(_tierSprites[2]));
            Assert.That(cloudRenderer.color, Is.EqualTo(_config.GetCloudColor(2)));
            AssertSpriteWidthMatchesCollider(cloudRenderer, collider);
            Assert.That(_cloud.transform.localScale.x * collider.radius,
                Is.EqualTo(_config.GetCloudRadius(3)).Within(0.0001f));

            SpriteRenderer glowRenderer = GetChargeGlowRenderer();
            Assert.That(glowRenderer, Is.Not.Null);
            Assert.That(glowRenderer.enabled, Is.True);
            Assert.That(glowRenderer.color.a, Is.EqualTo(_config.ChargedGlowAlpha / 2f).Within(0.0001f));
        }

        [Test]
        public void Activate_AfterDeactivation_ResetsTierAndChargeGlow()
        {
            Assert.That(_cloud.Initialize(_config, _chargeGlowSprite), Is.True);
            _cloud.Activate(0, Vector3.zero);
            _cloud.SetMergedState(3, Vector2.zero, Vector2.zero, _config.ChargeDuration);
            _cloud.Deactivate();

            _cloud.Activate(2, Vector3.zero);

            Assert.That(_cloud.Tier, Is.EqualTo(GameConfig.FirstCloudTier));
            Assert.That(_cloud.GetComponent<SpriteRenderer>().sprite, Is.SameAs(_tierSprites[0]));
            Assert.That(_cloud.GetComponent<SpriteRenderer>().color, Is.EqualTo(_config.GetCloudColor(2)));
            Assert.That(_cloud.IsCharged, Is.False);
            SpriteRenderer glowRenderer = GetChargeGlowRenderer();
            Assert.That(glowRenderer, Is.Not.Null);
            Assert.That(glowRenderer.enabled, Is.False);
        }

        [Test]
        public void Initialize_WithoutEveryTierSprite_FailsSafely()
        {
            Sprite[] incompleteTierSprites = { _tierSprites[0], null, _tierSprites[2] };
            SetPrivateField(_config, "tierSprites", incompleteTierSprites);

            Assert.That(_config.HasAllCloudTierSprites, Is.False);
            Assert.That(_cloud.Initialize(_config, _chargeGlowSprite), Is.False);
        }

        private void AssertSpriteWidthMatchesCollider(SpriteRenderer cloudRenderer, CircleCollider2D collider)
        {
            float spriteWidth = cloudRenderer.sprite.bounds.size.x * _cloud.transform.lossyScale.x;
            float colliderDiameter = collider.radius * 2f * _cloud.transform.lossyScale.x;
            Assert.That(spriteWidth, Is.EqualTo(colliderDiameter).Within(0.0001f));
        }

        private SpriteRenderer GetChargeGlowRenderer()
        {
            SpriteRenderer[] renderers = _cloud.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (SpriteRenderer renderer in renderers)
            {
                if (renderer.gameObject != _cloud.gameObject)
                {
                    return renderer;
                }
            }

            return null;
        }

        private static Sprite CreateSprite(int width, int height, out Texture2D texture)
        {
            texture = new Texture2D(width, height);
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void SetPrivateField<T>(GameConfig target, string fieldName, T value)
        {
            FieldInfo field = typeof(GameConfig).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Could not find GameConfig field '{fieldName}'.");
            field.SetValue(target, value);
        }
    }
}