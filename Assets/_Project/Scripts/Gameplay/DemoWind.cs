using Cloudburst.Core;
using UnityEngine;

namespace Cloudburst.Gameplay
{
    public sealed class DemoWind : MonoBehaviour
    {
        [SerializeField] private CloudSpawner cloudSpawner;
        [SerializeField] private WindInput windInput;

        private DemoCloudCandidate[] _cloudCandidates;
        private Cloud _sourceCloud;
        private Cloud _targetCloud;
        private float _moveTimer;
        private bool _wasDemoActive;

        private void Awake()
        {
            if (cloudSpawner == null || cloudSpawner.Config == null || windInput == null)
            {
                Debug.LogError("DemoWind requires a CloudSpawner and WindInput.", this);
                enabled = false;
                return;
            }

            _cloudCandidates = new DemoCloudCandidate[cloudSpawner.Config.PooledCloudCount];
        }

        private void OnDisable()
        {
            ClearCurrentWind();
            _wasDemoActive = false;
            _moveTimer = 0f;
        }

        private void Update()
        {
            if (cloudSpawner == null || !cloudSpawner.IsDemo)
            {
                if (_wasDemoActive)
                {
                    ClearCurrentWind();
                    _wasDemoActive = false;
                    _moveTimer = 0f;
                }

                return;
            }

            if (!_wasDemoActive)
            {
                _wasDemoActive = true;
                _moveTimer = 0f;
            }

            if (_sourceCloud != null &&
                (_targetCloud == null || !_sourceCloud.gameObject.activeSelf || !_targetCloud.gameObject.activeSelf))
            {
                ClearCurrentWind();
            }

            _moveTimer += Time.deltaTime;
            if (_moveTimer >= cloudSpawner.Config.DemoMoveInterval)
            {
                _moveTimer = 0f;
                SelectCloudPair();
            }

            if (_sourceCloud == null || _targetCloud == null)
            {
                return;
            }

            Vector2 sourcePosition = _sourceCloud.transform.position;
            Vector2 targetPosition = _targetCloud.transform.position;
            Vector2 direction = targetPosition - sourcePosition;
            if (direction.sqrMagnitude <= 0f)
            {
                ClearCurrentWind();
                return;
            }

            windInput.SetDemoWind(sourcePosition, direction.normalized);
        }

        private void SelectCloudPair()
        {
            var activeClouds = cloudSpawner.ActiveClouds;
            int cloudCount = Mathf.Min(activeClouds.Count, _cloudCandidates.Length);
            if (cloudCount < 2)
            {
                ClearCurrentWind();
                return;
            }

            for (int index = 0; index < cloudCount; index++)
            {
                Cloud cloud = activeClouds[index];
                Vector2 position = cloud.transform.position;
                _cloudCandidates[index] = new DemoCloudCandidate(cloud.ColorId, position.x, position.y);
            }

            int startIndex = Random.Range(0, cloudCount);
            for (int offset = 0; offset < cloudCount; offset++)
            {
                int sourceIndex = (startIndex + offset) % cloudCount;
                int targetIndex = DemoWindRules.FindNearestSameColourIndex(_cloudCandidates, sourceIndex);

                // Entries past cloudCount are stale data from earlier frames; ignore them.
                if (targetIndex < 0 || targetIndex >= cloudCount)
                {
                    continue;
                }

                _sourceCloud = activeClouds[sourceIndex];
                _targetCloud = activeClouds[targetIndex];
                return;
            }

            ClearCurrentWind();
        }

        private void ClearCurrentWind()
        {
            _sourceCloud = null;
            _targetCloud = null;
            if (windInput != null)
            {
                windInput.ClearDemoWind();
            }
        }
    }
}