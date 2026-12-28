using Cloudburst.Core;
using UnityEngine;

namespace Cloudburst.Gameplay
{
    public sealed class JetVisuals : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Sprite jetSprite;

        private GameConfig _config;
        private TrailRenderer _contrail;
        private Material _contrailMaterial;
        private float _baseViewportY;

        private void Start()
        {
            if (gameManager == null || gameManager.Config == null || worldCamera == null || jetSprite == null)
            {
                Debug.LogError("JetVisuals requires a GameManager with a GameConfig, a camera, and the jet sprite.", this);
                enabled = false;
                return;
            }

            _config = gameManager.Config;
            _baseViewportY = Mathf.Max(
                _config.FlightLineViewportY - _config.JetBelowFlightLineViewportOffset,
                0f);
            CreateJetSprite();
            CreateContrail();
            UpdatePosition();
        }

        private void Update()
        {
            if (_config != null)
            {
                UpdatePosition();
            }
        }

        private void OnDestroy()
        {
            if (_contrailMaterial != null)
            {
                Destroy(_contrailMaterial);
            }
        }

        private void CreateJetSprite()
        {
            GameObject jetObject = new("Jet Sprite");
            jetObject.transform.SetParent(transform, false);
            SpriteRenderer jetRenderer = jetObject.AddComponent<SpriteRenderer>();
            jetRenderer.sprite = jetSprite;
            jetRenderer.sortingOrder = _config.JetSortingOrder;
            jetObject.transform.localScale = Vector3.one * _config.JetScale;
            jetObject.transform.localPosition = -jetSprite.bounds.center * _config.JetScale;
        }

        private void CreateContrail()
        {
            _contrail = gameObject.AddComponent<TrailRenderer>();
            _contrail.time = _config.JetContrailDuration;
            _contrail.startWidth = _config.JetContrailWidth;
            _contrail.endWidth = 0f;
            _contrail.startColor = Color.white;
            _contrail.endColor = new Color(1f, 1f, 1f, 0f);
            _contrail.sortingOrder = _config.JetContrailSortingOrder;

            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            if (shader == null)
            {
                Debug.LogWarning("No supported shader was found for the jet contrail.", this);
                _contrail.enabled = false;
                return;
            }

            _contrailMaterial = new Material(shader);
            _contrail.sharedMaterial = _contrailMaterial;
        }

        private void UpdatePosition()
        {
            float planeDepth = worldCamera.WorldToViewportPoint(new Vector3(0f, 0f, gameManager.CloudPlaneZ)).z;
            Vector3 position = worldCamera.ViewportToWorldPoint(new Vector3(0.5f, _baseViewportY, planeDepth));
            float bob = Mathf.Sin(Time.time * _config.JetBobFrequency * Mathf.PI * 2f) * _config.JetBobAmplitude;
            transform.position = position + worldCamera.transform.up * bob;
        }
    }
}