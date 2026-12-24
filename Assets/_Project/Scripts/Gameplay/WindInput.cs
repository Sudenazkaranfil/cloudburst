using System.Collections.Generic;
using Cloudburst.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cloudburst.Gameplay
{
    public sealed class WindInput : MonoBehaviour
    {
        [SerializeField] private CloudSpawner cloudSpawner;
        [SerializeField] private Camera worldCamera;

        private readonly List<Cloud> _activeClouds = new();
        private Pointer _trackedPointer;
        private Vector2 _previousScreenPosition;
        private Vector2 _pendingWorldDelta;
        private Vector2 _pendingWindPosition;

        private void Awake()
        {
            if (cloudSpawner == null || cloudSpawner.Config == null || worldCamera == null)
            {
                Debug.LogError("WindInput requires a CloudSpawner and camera.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (cloudSpawner == null)
            {
                return;
            }

            cloudSpawner.CloudSpawned += TrackCloud;
            cloudSpawner.CloudReturned += ForgetCloud;

            var existingClouds = cloudSpawner.ActiveClouds;
            for (int index = 0; index < existingClouds.Count; index++)
            {
                TrackCloud(existingClouds[index]);
            }
        }

        private void OnDisable()
        {
            if (cloudSpawner != null)
            {
                cloudSpawner.CloudSpawned -= TrackCloud;
                cloudSpawner.CloudReturned -= ForgetCloud;
            }

            _activeClouds.Clear();
            ResetPointerTracking();
        }

        private void Update()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.isPressed)
            {
                ResetPointerTracking();
                return;
            }

            Vector2 screenPosition = pointer.position.ReadValue();
            if (pointer != _trackedPointer)
            {
                _trackedPointer = pointer;
                _previousScreenPosition = screenPosition;
                _pendingWorldDelta = Vector2.zero;
                return;
            }

            Vector2 screenDelta = screenPosition - _previousScreenPosition;
            _previousScreenPosition = screenPosition;
            if (screenDelta.sqrMagnitude <= 0f)
            {
                return;
            }

            float depth = cloudSpawner.CloudPlaneZ - worldCamera.transform.position.z;
            Vector3 currentWorld = worldCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, depth));
            Vector2 previousScreenPosition = screenPosition - screenDelta;
            Vector3 previousWorld = worldCamera.ScreenToWorldPoint(new Vector3(previousScreenPosition.x, previousScreenPosition.y, depth));

            Vector2 currentWorldPosition = new(currentWorld.x, currentWorld.y);
            Vector2 previousWorldPosition = new(previousWorld.x, previousWorld.y);
            _pendingWorldDelta += currentWorldPosition - previousWorldPosition;
            _pendingWindPosition = (currentWorldPosition + previousWorldPosition) * 0.5f;
        }

        private void FixedUpdate()
        {
            Vector2 dragDirection = _pendingWorldDelta.normalized;
            _pendingWorldDelta = Vector2.zero;

            if (dragDirection.sqrMagnitude <= 0f)
            {
                return;
            }

            GameConfig config = cloudSpawner.Config;
            float windRadius = config.WindRadius;
            if (windRadius <= 0f)
            {
                return;
            }

            for (int index = 0; index < _activeClouds.Count; index++)
            {
                Cloud cloud = _activeClouds[index];
                float distance = Vector2.Distance(cloud.transform.position, _pendingWindPosition);
                float falloff = WindFalloff.Calculate(distance, windRadius);
                if (falloff <= 0f)
                {
                    continue;
                }

                cloud.ApplyWind(dragDirection * (config.WindStrength * falloff));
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
            _pendingWorldDelta = Vector2.zero;
        }
    }
}