using Cloudburst.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Cloudburst.Gameplay
{
    public sealed class CameraShake : MonoBehaviour
    {
        [SerializeField] private CloudSpawner cloudSpawner;
        [SerializeField] private Camera targetCamera;

        private GameConfig _config;
        private Vector3 _baseLocalPosition;
        private float _trauma;

        private void Awake()
        {
            if (cloudSpawner == null || cloudSpawner.Config == null || targetCamera == null)
            {
                Debug.LogError("CameraShake requires a CloudSpawner and target camera.", this);
                enabled = false;
                return;
            }

            _config = cloudSpawner.Config;
            _baseLocalPosition = targetCamera.transform.localPosition;
        }

        private void OnEnable()
        {
            if (cloudSpawner == null)
            {
                return;
            }

            cloudSpawner.StormTriggered += OnStormTriggered;
            cloudSpawner.FlightLineCrossed += OnFlightLineCrossed;
            cloudSpawner.SessionReset += ResetShake;
        }

        private void OnDisable()
        {
            if (cloudSpawner != null)
            {
                cloudSpawner.StormTriggered -= OnStormTriggered;
                cloudSpawner.FlightLineCrossed -= OnFlightLineCrossed;
                cloudSpawner.SessionReset -= ResetShake;
            }

            ResetShake();
        }

        private void Update()
        {
            _trauma = CameraShakeRules.DecayTrauma(_trauma, _config.CameraTraumaDecay, Time.unscaledDeltaTime);
            float magnitude = CameraShakeRules.GetShakeMagnitude(_trauma) * _config.CameraShakeMaximumOffset;
            Vector2 offset = Random.insideUnitCircle * magnitude;
            targetCamera.transform.localPosition = _baseLocalPosition + new Vector3(offset.x, offset.y, 0f);
        }

        private void OnStormTriggered(Vector2 position)
        {
            _trauma = CameraShakeRules.AddTrauma(_trauma, _config.StormCameraTrauma);
        }

        private void OnFlightLineCrossed(int tier, Vector2 position)
        {
            _trauma = CameraShakeRules.AddTrauma(_trauma, _config.PenaltyCameraTrauma);
        }

        private void ResetShake()
        {
            _trauma = 0f;
            if (targetCamera != null)
            {
                targetCamera.transform.localPosition = _baseLocalPosition;
            }
        }
    }
}