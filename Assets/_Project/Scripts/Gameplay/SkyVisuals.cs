using Cloudburst.Core;
using UnityEngine;

namespace Cloudburst.Gameplay
{
    [RequireComponent(typeof(Camera))]
    public sealed class SkyVisuals : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private Sprite starSprite;

        private Camera _worldCamera;
        private GameConfig _config;
        private SpriteRenderer[] _stars;

        private void Awake()
        {
            _worldCamera = GetComponent<Camera>();
        }

        private void OnEnable()
        {
            if (gameManager != null)
            {
                gameManager.AltitudeChanged += OnAltitudeChanged;
            }
        }

        private void OnDisable()
        {
            if (gameManager != null)
            {
                gameManager.AltitudeChanged -= OnAltitudeChanged;
            }
        }

        private void Start()
        {
            if (gameManager == null || gameManager.Config == null || starSprite == null)
            {
                Debug.LogError("SkyVisuals requires a GameManager with a GameConfig and a star sprite.", this);
                enabled = false;
                return;
            }

            _config = gameManager.Config;
            _worldCamera.clearFlags = CameraClearFlags.SolidColor;
            CreateStars();
            UpdateVisuals(gameManager.Altitude);
        }

        private void LateUpdate()
        {
            if (_config == null || _stars == null || _stars.Length == 0)
            {
                return;
            }

            UpdateStarPositions();
        }

        private void OnAltitudeChanged(int altitude)
        {
            if (_config != null)
            {
                UpdateVisuals(altitude);
            }
        }

        private void CreateStars()
        {
            _stars = new SpriteRenderer[_config.StarCount];
            for (int index = 0; index < _stars.Length; index++)
            {
                GameObject starObject = new($"Sky Star {index + 1}");
                starObject.transform.SetParent(transform, false);
                SpriteRenderer starRenderer = starObject.AddComponent<SpriteRenderer>();
                starRenderer.sprite = starSprite;
                starRenderer.sortingOrder = _config.StarSortingOrder;
                starObject.transform.localScale = Vector3.one * _config.StarSize;
                _stars[index] = starRenderer;
            }

            UpdateStarPositions();
        }

        private void UpdateVisuals(int altitude)
        {
            float skyProgress = AltitudeVisualRules.GetSkyProgress(altitude, _config.NearSpaceAltitude);
            _worldCamera.backgroundColor = _config.SkyGradient.Evaluate(skyProgress);

            float starProgress = AltitudeVisualRules.GetStarFadeProgress(
                altitude,
                _config.NearSpaceAltitude,
                _config.StarFadeInAltitudeRange);
            float starAlpha = starProgress * _config.StarMaximumAlpha;
            foreach (SpriteRenderer star in _stars)
            {
                star.color = new Color(1f, 1f, 1f, starAlpha);
                star.enabled = starAlpha > 0f;
            }
        }

        private void UpdateStarPositions()
        {
            float planeDepth = _worldCamera.WorldToViewportPoint(new Vector3(0f, 0f, gameManager.CloudPlaneZ)).z;
            for (int index = 0; index < _stars.Length; index++)
            {
                float viewportX = (index + 0.5f) / _stars.Length;
                float viewportY = Mathf.Repeat((index + 0.5f) * _config.StarVerticalStep, 1f);
                Vector3 worldPosition = _worldCamera.ViewportToWorldPoint(new Vector3(viewportX, viewportY, planeDepth));
                _stars[index].transform.position = worldPosition;
            }
        }
    }
}