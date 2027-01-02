using Cloudburst.Gameplay;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Cloudburst.Core
{
    public sealed class AudioManager : MonoBehaviour
    {
        private const float MinimumAudioPitch = 0.01f;

        [SerializeField] private GameManager gameManager;
        [SerializeField] private CloudSpawner cloudSpawner;
        [SerializeField] private WindInput windInput;

        private AudioSource[] _pooledSources;
        private AudioSource _windSource;
        private GameConfig _config;
        private int _nextSourceIndex;

        private void Awake()
        {
            if (gameManager == null || cloudSpawner == null || cloudSpawner.Config == null || windInput == null)
            {
                Debug.LogError("AudioManager requires a GameManager, CloudSpawner, and WindInput.", this);
                enabled = false;
                return;
            }

            _config = cloudSpawner.Config;
            CreateAudioSourcePool();
            CreateWindSource();
        }

        private void OnEnable()
        {
            if (gameManager == null || cloudSpawner == null)
            {
                return;
            }

            gameManager.StateChanged += OnStateChanged;
            gameManager.LightningTargetHit += OnLightningTargetHit;
            cloudSpawner.CloudsMerged += OnCloudsMerged;
            cloudSpawner.StormTriggered += OnStormTriggered;
            cloudSpawner.FlightLineCrossed += OnFlightLineCrossed;

            if (_windSource != null && _config.WindLoopClip != null && !_windSource.isPlaying)
            {
                _windSource.Play();
            }
        }

        private void OnDisable()
        {
            if (gameManager != null)
            {
                gameManager.StateChanged -= OnStateChanged;
                gameManager.LightningTargetHit -= OnLightningTargetHit;
            }

            if (cloudSpawner != null)
            {
                cloudSpawner.CloudsMerged -= OnCloudsMerged;
                cloudSpawner.StormTriggered -= OnStormTriggered;
                cloudSpawner.FlightLineCrossed -= OnFlightLineCrossed;
            }

            if (_pooledSources != null)
            {
                for (int index = 0; index < _pooledSources.Length; index++)
                {
                    _pooledSources[index].Stop();
                }
            }

            if (_windSource != null)
            {
                _windSource.Stop();
                _windSource.volume = 0f;
            }
        }

        private void Update()
        {
            if (_windSource == null || _config.WindLoopClip == null)
            {
                return;
            }

            if (!_windSource.isPlaying)
            {
                _windSource.Play();
            }

            float normalizedSpeed = Mathf.Clamp01(windInput.DragSpeed / _config.MaximumWindInputSpeed);
            float windActivity = windInput.IsDragging ? normalizedSpeed : windInput.IsDemoWindActive ? 1f : 0f;
            float volumeScale = cloudSpawner.IsDemo ? _config.DemoVolume : 1f;
            float targetVolume = windActivity * _config.WindLoopMaximumVolume * _config.MasterVolume * volumeScale;
            float volumeStep = _config.WindVolumeFadeSpeed * Time.unscaledDeltaTime;
            _windSource.volume = Mathf.MoveTowards(_windSource.volume, targetVolume, volumeStep);
        }

        private void CreateAudioSourcePool()
        {
            int poolSize = _config.PooledAudioSourceCount;
            _pooledSources = new AudioSource[poolSize];
            for (int index = 0; index < poolSize; index++)
            {
                GameObject sourceObject = new($"Pooled Audio Source {index}");
                sourceObject.transform.SetParent(transform, false);
                _pooledSources[index] = ConfigureSource(sourceObject.AddComponent<AudioSource>());
            }
        }

        private void CreateWindSource()
        {
            GameObject sourceObject = new("Wind Loop Audio Source");
            sourceObject.transform.SetParent(transform, false);
            _windSource = ConfigureSource(sourceObject.AddComponent<AudioSource>());
            _windSource.clip = _config.WindLoopClip;
            _windSource.loop = true;
            _windSource.volume = 0f;
        }

        private static AudioSource ConfigureSource(AudioSource source)
        {
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 1f;
            return source;
        }

        private void OnCloudsMerged(int resultingTier, Vector2 position)
        {
            int tierSteps = Mathf.Max(resultingTier - GameConfig.FirstCloudTier, 0);
            float basePitch = _config.MergePitch + tierSteps * _config.MergePitchPerTier;
            float minimumPitch = Mathf.Max(basePitch - _config.MergePitchVariation, MinimumAudioPitch);
            float maximumPitch = Mathf.Max(basePitch + _config.MergePitchVariation, minimumPitch);
            PlayOneShot(_config.MergePopClip, Random.Range(minimumPitch, maximumPitch));
        }

        private void OnStormTriggered(Vector2 position)
        {
            PlayOneShot(_config.StormThunderClip, 1f);
        }

        private void OnFlightLineCrossed(int tier, Vector2 position)
        {
            PlayOneShot(_config.PenaltyClip, 1f);
        }

        private void OnLightningTargetHit(Vector2 position, bool isDemo)
        {
            PlayOneShot(_config.LightningTargetZapClip, 1f);
        }

        private void OnStateChanged(GameState state)
        {
            if (state == GameState.Playing)
            {
                PlayOneShot(_config.StartChimeClip, 1f);
            }
            else if (state == GameState.GameOver)
            {
                PlayOneShot(_config.EndChimeClip, 1f);
            }
        }

        private void PlayOneShot(AudioClip clip, float pitch)
        {
            if (clip == null || _pooledSources == null || _pooledSources.Length == 0)
            {
                return;
            }

            AudioSource source = _pooledSources[_nextSourceIndex];
            _nextSourceIndex = (_nextSourceIndex + 1) % _pooledSources.Length;
            source.Stop();
            source.pitch = pitch;
            float volumeScale = cloudSpawner.IsDemo ? _config.DemoVolume : 1f;
            source.PlayOneShot(clip, _config.MasterVolume * volumeScale);
        }
    }
}