using System.Collections;
using Cloudburst.Core;
using Cloudburst.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cloudburst.UI
{
    public sealed class SessionUI : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text altitudeText;
        [SerializeField] private TMP_Text zoneText;
        [SerializeField] private TMP_Text readyTitleText;
        [SerializeField] private TMP_Text readyPromptText;
        [SerializeField] private TMP_Text finalScoreText;
        [SerializeField] private TMP_Text newRecordText;
        [SerializeField] private TMP_Text playAgainLabel;
        [SerializeField] private GameObject readyPanel;
        [SerializeField] private GameObject playingHud;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Image flightLineImage;

        private Coroutine _flightLineFlash;
        private Color _flightLineBaseColor;
        private bool _flightLineConfigured;
        private Coroutine _recordBounce;
        private Vector3 _recordTextBaseScale;
        private Vector3 _readyPromptBaseScale;

        private void Awake()
        {
            if (gameManager == null || timeText == null || altitudeText == null || readyTitleText == null ||
                readyPromptText == null || finalScoreText == null || newRecordText == null || playAgainLabel == null || readyPanel == null ||
                playingHud == null || gameOverPanel == null || playAgainButton == null || flightLineImage == null)
            {
                Debug.LogError("SessionUI requires the manager, panels, TMP labels, play button, and flight line image.", this);
                enabled = false;
                return;
            }

            readyTitleText.text = "Cloudburst";
            readyPromptText.text = "TOUCH TO PLAY";
            playAgainLabel.text = "Play again";
            newRecordText.text = "NEW RECORD!";
            _recordTextBaseScale = newRecordText.rectTransform.localScale;
            _readyPromptBaseScale = readyPromptText.rectTransform.localScale;
            newRecordText.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (gameManager == null)
            {
                return;
            }

            gameManager.StateChanged += OnStateChanged;
            gameManager.TimeRemainingChanged += OnTimeRemainingChanged;
            gameManager.AltitudeChanged += OnAltitudeChanged;
            gameManager.ScoreFeedback += OnScoreFeedback;

            if (playAgainButton != null)
            {
                playAgainButton.onClick.AddListener(gameManager.StartNewSession);
            }
        }

        private void OnDisable()
        {
            if (gameManager == null)
            {
                return;
            }

            gameManager.StateChanged -= OnStateChanged;
            gameManager.TimeRemainingChanged -= OnTimeRemainingChanged;
            gameManager.AltitudeChanged -= OnAltitudeChanged;
            gameManager.ScoreFeedback -= OnScoreFeedback;
            StopFlightLineFlash();
            StopRecordBounce();

            if (playAgainButton != null)
            {
                playAgainButton.onClick.RemoveListener(gameManager.StartNewSession);
            }
        }

        private void Start()
        {
            if (gameManager == null || gameManager.Config == null)
            {
                return;
            }

            readyPromptText.fontSize = gameManager.Config.ReadyPromptFontSize;
            _readyPromptBaseScale = readyPromptText.rectTransform.localScale;
            ConfigureFlightLine();
            OnStateChanged(gameManager.State);
            OnTimeRemainingChanged(gameManager.TimeRemaining);
            OnAltitudeChanged(gameManager.Altitude);
        }

        private void Update()
        {
            if (gameManager == null || gameManager.Config == null || gameManager.State != GameState.Ready)
            {
                return;
            }

            float pulsePhase = Time.unscaledTime / gameManager.Config.ReadyPromptPulsePeriod * Mathf.PI * 2f;
            float pulse = (Mathf.Sin(pulsePhase) + 1f) * 0.5f;
            float scale = Mathf.Lerp(1f, gameManager.Config.ReadyPromptPulseScale, pulse);
            readyPromptText.rectTransform.localScale = _readyPromptBaseScale * scale;
        }

        private void OnStateChanged(GameState state)
        {
            bool isReady = state == GameState.Ready;
            bool isPlaying = state == GameState.Playing;
            bool isGameOver = state == GameState.GameOver;

            readyPanel.SetActive(isReady);
            playingHud.SetActive(isPlaying);
            gameOverPanel.SetActive(isGameOver);
            flightLineImage.gameObject.SetActive(isPlaying);
            if (isReady)
            {
                readyPromptText.rectTransform.localScale = _readyPromptBaseScale;
            }
            if (!isPlaying)
            {
                StopFlightLineFlash();
            }

            if (isGameOver)
            {
                finalScoreText.text = $"You reached {gameManager.Altitude} m";
            }

            if (isGameOver && gameManager.LastSessionWasNewRecord)
            {
                newRecordText.gameObject.SetActive(true);
                StartRecordBounce();
            }
            else
            {
                StopRecordBounce();
                newRecordText.gameObject.SetActive(false);
            }
        }

        private void OnTimeRemainingChanged(float timeRemaining)
        {
            timeText.text = $"Time: {Mathf.CeilToInt(timeRemaining)}";
        }

        private void OnAltitudeChanged(int altitude)
        {
            altitudeText.text = $"Altitude: {altitude} m";
            if (zoneText != null && gameManager != null && gameManager.Config != null)
            {
                zoneText.text = AltitudeVisualRules.GetZoneLabel(AltitudeVisualRules.GetZone(
                    altitude,
                    gameManager.Config.StratosphereAltitude,
                    gameManager.Config.NearSpaceAltitude));
            }

            if (gameManager != null && gameManager.State == GameState.GameOver)
            {
                finalScoreText.text = $"You reached {altitude} m";
            }
        }

        private void OnScoreFeedback(int amount, Vector2 position, bool isPenalty)
        {
            if (!isPenalty || gameManager == null || !gameManager.IsPlaying)
            {
                return;
            }

            StopFlightLineFlash();
            _flightLineFlash = StartCoroutine(FlashFlightLine());
        }

        private IEnumerator FlashFlightLine()
        {
            GameConfig config = gameManager.Config;
            float duration = config.FlightLineFlashDuration;
            Color flashColor = config.FlightLinePenaltyFlashColor;
            flightLineImage.color = flashColor;

            if (duration <= 0f)
            {
                flightLineImage.color = _flightLineBaseColor;
                _flightLineFlash = null;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                flightLineImage.color = Color.Lerp(flashColor, _flightLineBaseColor, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            flightLineImage.color = _flightLineBaseColor;
            _flightLineFlash = null;
        }

        private void StopFlightLineFlash()
        {
            if (_flightLineFlash != null)
            {
                StopCoroutine(_flightLineFlash);
                _flightLineFlash = null;
            }

            if (_flightLineConfigured && flightLineImage != null)
            {
                flightLineImage.color = _flightLineBaseColor;
            }
        }

        private void StartRecordBounce()
        {
            StopRecordBounce();
            _recordBounce = StartCoroutine(BounceNewRecord());
        }

        private IEnumerator BounceNewRecord()
        {
            float duration = gameManager.Config.NewRecordBounceDuration;
            if (duration <= 0f)
            {
                _recordTextBaseScale = newRecordText.rectTransform.localScale;
                _recordBounce = null;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float bounce = Mathf.Sin(progress * Mathf.PI);
                float scale = 1f + bounce * (gameManager.Config.NewRecordBounceScale - 1f);
                newRecordText.rectTransform.localScale = _recordTextBaseScale * scale;
                yield return null;
            }

            newRecordText.rectTransform.localScale = _recordTextBaseScale;
            _recordBounce = null;
        }

        private void StopRecordBounce()
        {
            if (_recordBounce != null)
            {
                StopCoroutine(_recordBounce);
                _recordBounce = null;
            }

            if (newRecordText != null)
            {
                newRecordText.rectTransform.localScale = _recordTextBaseScale;
            }
        }

        private void ConfigureFlightLine()
        {
            RectTransform lineTransform = flightLineImage.rectTransform;
            float viewportY = gameManager.Config.FlightLineViewportY;
            lineTransform.anchorMin = new Vector2(0f, viewportY);
            lineTransform.anchorMax = new Vector2(1f, viewportY);
            lineTransform.pivot = new Vector2(0.5f, 0.5f);
            lineTransform.anchoredPosition = Vector2.zero;
            lineTransform.sizeDelta = new Vector2(0f, gameManager.Config.FlightLineThickness);
            flightLineImage.color = gameManager.Config.FlightLineColor;
            _flightLineBaseColor = gameManager.Config.FlightLineColor;
            _flightLineConfigured = true;
            flightLineImage.raycastTarget = false;
        }
    }
}