using Cloudburst.Core;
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
        [SerializeField] private TMP_Text readyTitleText;
        [SerializeField] private TMP_Text readyPromptText;
        [SerializeField] private TMP_Text finalScoreText;
        [SerializeField] private TMP_Text playAgainLabel;
        [SerializeField] private GameObject readyPanel;
        [SerializeField] private GameObject playingHud;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Image flightLineImage;

        private void Awake()
        {
            if (gameManager == null || timeText == null || altitudeText == null || readyTitleText == null ||
                readyPromptText == null || finalScoreText == null || playAgainLabel == null || readyPanel == null ||
                playingHud == null || gameOverPanel == null || playAgainButton == null || flightLineImage == null)
            {
                Debug.LogError("SessionUI requires the manager, panels, TMP labels, play button, and flight line image.", this);
                enabled = false;
                return;
            }

            readyTitleText.text = "Cloudburst";
            readyPromptText.text = "Touch to start";
            playAgainLabel.text = "Play again";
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

            ConfigureFlightLine();
            OnStateChanged(gameManager.State);
            OnTimeRemainingChanged(gameManager.TimeRemaining);
            OnAltitudeChanged(gameManager.Altitude);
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

            if (isGameOver)
            {
                finalScoreText.text = $"You reached {gameManager.Altitude} m";
            }
        }

        private void OnTimeRemainingChanged(float timeRemaining)
        {
            timeText.text = $"Time: {Mathf.CeilToInt(timeRemaining)}";
        }

        private void OnAltitudeChanged(int altitude)
        {
            altitudeText.text = $"Altitude: {altitude} m";
            if (gameManager != null && gameManager.State == GameState.GameOver)
            {
                finalScoreText.text = $"You reached {altitude} m";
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
            flightLineImage.raycastTarget = false;
        }
    }
}