using Cloudburst.Core;
using TMPro;
using UnityEngine;

namespace Cloudburst.UI
{
    public sealed class ScoreFeedback : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TextMeshPro textPrefab;

        private sealed class TextEntry
        {
            public TextMeshPro Text;
            public Vector3 StartPosition;
            public Color BaseColor;
            public float Elapsed;
            public bool IsActive;
        }

        private GameConfig _config;
        private TextEntry[] _pool;
        private int _nextPoolIndex;

        private void OnEnable()
        {
            if (gameManager == null)
            {
                return;
            }

            gameManager.ScoreFeedback += OnScoreFeedback;
            gameManager.StateChanged += OnStateChanged;
        }

        private void Start()
        {
            if (gameManager == null || gameManager.Config == null || textPrefab == null)
            {
                Debug.LogError("ScoreFeedback requires a GameManager and a world-space TextMeshPro prefab.", this);
                enabled = false;
                return;
            }

            _config = gameManager.Config;
            _pool = new TextEntry[_config.ScoreTextPoolSize];
            for (int index = 0; index < _pool.Length; index++)
            {
                TextMeshPro text = Instantiate(textPrefab, transform);
                text.gameObject.SetActive(false);
                _pool[index] = new TextEntry { Text = text };
            }
        }

        private void OnDisable()
        {
            if (gameManager != null)
            {
                gameManager.ScoreFeedback -= OnScoreFeedback;
                gameManager.StateChanged -= OnStateChanged;
            }

            ClearPool();
        }

        private void Update()
        {
            if (_config == null || _pool == null || _config.ScoreTextDuration <= 0f)
            {
                return;
            }

            for (int index = 0; index < _pool.Length; index++)
            {
                TextEntry entry = _pool[index];
                if (!entry.IsActive)
                {
                    continue;
                }

                entry.Elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(entry.Elapsed / _config.ScoreTextDuration);
                entry.Text.transform.position = entry.StartPosition + Vector3.up * (_config.ScoreTextRiseSpeed * entry.Elapsed);
                Color color = entry.BaseColor;
                color.a = entry.BaseColor.a * (1f - progress);
                entry.Text.color = color;

                if (progress >= 1f)
                {
                    entry.IsActive = false;
                    entry.Text.gameObject.SetActive(false);
                }
            }
        }

        private void OnScoreFeedback(int amount, Vector2 position, bool isPenalty)
        {
            if (_config == null || _pool == null || amount <= 0 || !gameManager.IsPlaying)
            {
                return;
            }

            TextEntry entry = _pool[_nextPoolIndex];
            _nextPoolIndex = (_nextPoolIndex + 1) % _pool.Length;
            entry.Elapsed = 0f;
            entry.IsActive = _config.ScoreTextDuration > 0f;
            entry.StartPosition = new Vector3(position.x, position.y, textPrefab.transform.position.z) +
                                  Vector3.up * _config.ScoreTextOffset;
            entry.BaseColor = isPenalty ? _config.PenaltyTextColor : _config.ScoreTextColor;
            entry.Text.text = isPenalty ? $"-{amount} m" : $"+{amount} m";
            entry.Text.color = entry.BaseColor;
            entry.Text.transform.position = entry.StartPosition;
            entry.Text.gameObject.SetActive(entry.IsActive);
        }

        private void OnStateChanged(GameState state)
        {
            if (state != GameState.Playing)
            {
                ClearPool();
            }
        }

        private void ClearPool()
        {
            if (_pool == null)
            {
                return;
            }

            for (int index = 0; index < _pool.Length; index++)
            {
                TextEntry entry = _pool[index];
                entry.IsActive = false;
                if (entry.Text != null)
                {
                    entry.Text.gameObject.SetActive(false);
                }
            }

            _nextPoolIndex = 0;
        }
    }
}