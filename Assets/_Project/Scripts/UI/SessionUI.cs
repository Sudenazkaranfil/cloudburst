using System.Collections;
using System.Collections.Generic;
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
        [SerializeField] private TMP_Text reactionStatsText;
        [SerializeField] private TMP_Text newRecordText;
        [SerializeField] private TMP_Text playAgainLabel;
        [SerializeField] private GameObject readyPanel;
        [SerializeField] private GameObject playingHud;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Image flightLineImage;
        [SerializeField] private TMP_Text readyBoothText;
        [SerializeField] private TMP_Text gameOverBoothText;
        [SerializeField] private Image readyBoothProgress;
        [SerializeField] private Image gameOverBoothProgress;
        [SerializeField] private Transform readyLeaderboardContainer;
        [SerializeField] private Transform gameOverLeaderboardContainer;
        [SerializeField] private LeaderboardRowView leaderboardRowPrefab;
        [SerializeField] private InitialsEntryPanel initialsEntryPanel;
        [SerializeField] private TMP_Text spaceReachedText;
        [SerializeField] private TMP_Text staffResetText;
        private Coroutine _flightLineFlash;
        private Color _flightLineBaseColor;
        private bool _flightLineConfigured;
        private Coroutine _recordBounce;
        private Coroutine _spaceReachedMessage;
        private Coroutine _staffResetMessage;
        private Vector3 _recordTextBaseScale;
        private Vector3 _readyPromptBaseScale;
        private readonly List<LeaderboardRowView> _readyRows = new();
        private readonly List<LeaderboardRowView> _gameOverRows = new();

        private void Awake()
        {
            if (gameManager == null || timeText == null || altitudeText == null || readyTitleText == null ||
                readyPromptText == null || finalScoreText == null || reactionStatsText == null || newRecordText == null ||
                playAgainLabel == null || readyPanel == null ||
                playingHud == null || gameOverPanel == null || playAgainButton == null || flightLineImage == null ||
                readyBoothText == null || gameOverBoothText == null || readyBoothProgress == null || gameOverBoothProgress == null ||
                readyLeaderboardContainer == null || gameOverLeaderboardContainer == null || leaderboardRowPrefab == null ||
                initialsEntryPanel == null || spaceReachedText == null || staffResetText == null)
            {
                Debug.LogError("SessionUI requires the session panels, daily display, leaderboard row prefab, initials panel, and message labels.", this);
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
            reactionStatsText.gameObject.SetActive(false);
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
            gameManager.DailyDataChanged += OnDailyDataChanged;
            gameManager.SpaceReached += OnSpaceReached;
            gameManager.StaffResetConfirmed += OnStaffResetConfirmed;
            initialsEntryPanel.InitialsChanged += OnInitialsChanged;
            initialsEntryPanel.Confirmed += OnInitialsConfirmed;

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
            gameManager.DailyDataChanged -= OnDailyDataChanged;
            gameManager.SpaceReached -= OnSpaceReached;
            gameManager.StaffResetConfirmed -= OnStaffResetConfirmed;
            initialsEntryPanel.InitialsChanged -= OnInitialsChanged;
            initialsEntryPanel.Confirmed -= OnInitialsConfirmed;
            StopFlightLineFlash();
            StopRecordBounce();
            StopMessage(ref _spaceReachedMessage, spaceReachedText);
            StopMessage(ref _staffResetMessage, staffResetText);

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
            EnsureLeaderboardRows();
            spaceReachedText.gameObject.SetActive(false);
            staffResetText.gameObject.SetActive(false);
            OnStateChanged(gameManager.State);
            OnTimeRemainingChanged(gameManager.TimeRemaining);
            OnAltitudeChanged(gameManager.Altitude);
            RefreshDailyPanels(false);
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

            UpdateReactionStatsLine(isGameOver);

            if (isGameOver && gameManager.HasPendingInitials)
            {
                initialsEntryPanel.Show(gameManager.PendingInitials, gameManager.Config.InitialsButtonMinimumSize);
            }
            else
            {
                initialsEntryPanel.Hide();
            }

            RefreshDailyPanels(isGameOver);
            UpdateGameOverDailyDisplay(isGameOver);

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

        private void UpdateReactionStatsLine(bool isGameOver)
        {
            ReactionStats stats = gameManager.ReactionStats;
            bool showReactionStats = isGameOver && stats.Count > 0;
            reactionStatsText.gameObject.SetActive(showReactionStats);
            if (!showReactionStats)
            {
                return;
            }

            string average = stats.Hits > 0 ? stats.AverageReactionMilliseconds.ToString() : "—";
            string best = stats.Hits > 0 ? stats.BestReactionMilliseconds.ToString() : "—";
            reactionStatsText.text = $"Reaction: avg {average} ms, best {best} ms ({stats.Hits}/{stats.Count} hits)";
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

        private void OnDailyDataChanged(DailyLeaderboardData data, LeaderboardEntry highlightedEntry)
        {
            bool isGameOver = gameManager.State == GameState.GameOver;
            if (isGameOver && !gameManager.HasPendingInitials)
            {
                initialsEntryPanel.Hide();
            }

            RefreshDailyPanels(isGameOver, data, highlightedEntry);
            UpdateGameOverDailyDisplay(isGameOver);
        }

        private void OnInitialsChanged(string initials)
        {
            gameManager.SetPendingInitials(initials);
        }

        private void OnInitialsConfirmed()
        {
            gameManager.ConfirmPendingInitials();
            initialsEntryPanel.Hide();
            UpdateGameOverDailyDisplay(gameManager.State == GameState.GameOver);
        }

        private void UpdateGameOverDailyDisplay(bool isGameOver)
        {
            bool shouldShow = SessionDailyDisplayRules.ShouldShowGameOverDailyDisplay(
                isGameOver,
                initialsEntryPanel.gameObject.activeSelf);
            gameOverLeaderboardContainer.gameObject.SetActive(shouldShow);
            gameOverBoothText.gameObject.SetActive(shouldShow);
            gameOverBoothProgress.gameObject.SetActive(shouldShow);
        }

        private void OnSpaceReached()
        {
            ShowMessage(spaceReachedText, "WE REACHED SPACE!", gameManager.Config.SpaceReachedMessageDuration,
                ref _spaceReachedMessage);
        }

        private void OnStaffResetConfirmed()
        {
            ShowMessage(staffResetText, "Today's leaderboard and booth total cleared.",
                gameManager.Config.StaffResetConfirmationDuration, ref _staffResetMessage);
        }
        
        // Rows are created on first use: GameManager.Start can publish state before this Start runs.
        private void EnsureLeaderboardRows()
        {
            if (_readyRows.Count > 0 || gameManager == null || gameManager.Config == null)
            {
                return;
            }

            CreateLeaderboardRows(readyLeaderboardContainer, _readyRows,
                gameManager.Config.ReadyLeaderboardCount + LeaderboardRules.SampleRowCount);
            CreateLeaderboardRows(gameOverLeaderboardContainer, _gameOverRows,
                gameManager.Config.GameOverLeaderboardCount + LeaderboardRules.SampleRowCount);
        }

        private void CreateLeaderboardRows(Transform container, List<LeaderboardRowView> rows, int rowCount)
        {
            for (int index = 0; index < rowCount; index++)
            {
                LeaderboardRowView row = Instantiate(leaderboardRowPrefab, container, false);
                row.gameObject.SetActive(false);
                rows.Add(row);
            }
        }

        private void RefreshDailyPanels(bool isGameOver)
        {
            RefreshDailyPanels(isGameOver, gameManager.DailyData, gameManager.LastSavedLeaderboardEntry);
        }

        private void RefreshDailyPanels(bool isGameOver, DailyLeaderboardData data, LeaderboardEntry highlightedEntry)
        {
            if (data == null || gameManager.Config == null)
            {
                return;
            }

            EnsureLeaderboardRows();
            
            GameConfig config = gameManager.Config;
            float totalKm = data.BoothTotalAltitude / (float)DailyLeaderboardRules.MetersPerKilometre;
            string totalLabel = $"Booth today: {totalKm:0.0} km / {config.BoothGoalKm:0.#} km to space";
            readyBoothText.text = totalLabel;
            gameOverBoothText.text = totalLabel;
            float progress = Mathf.Clamp01(data.BoothTotalAltitude / (float)config.BoothGoalAltitude);
            SetProgress(readyBoothProgress, progress);
            SetProgress(gameOverBoothProgress, progress);

            int readyCount = Mathf.Min(config.ReadyLeaderboardCount, data.Entries.Count);
            int gameOverCount = Mathf.Min(config.GameOverLeaderboardCount, data.Entries.Count);
            PopulateLeaderboard(_readyRows, data, readyCount, config.DeveloperBestAltitude, null);
            PopulateLeaderboard(_gameOverRows, data, gameOverCount, config.DeveloperBestAltitude,
                isGameOver ? highlightedEntry : null);
        }

        private void PopulateLeaderboard(List<LeaderboardRowView> rows, DailyLeaderboardData data, int entryCount,
            int developerBestAltitude, LeaderboardEntry highlightedEntry)
        {
            for (int index = 0; index < entryCount; index++)
            {
                LeaderboardEntry entry = data.Entries[index];
                rows[index].Set(entry.Initials, entry.Altitude, entry.Time,
                    ReferenceEquals(entry, highlightedEntry));
                rows[index].gameObject.SetActive(true);
            }

            int sampleIndex = entryCount;
            rows[sampleIndex].Set("DEV (sample)", developerBestAltitude, "SAMPLE", false);
            rows[sampleIndex].gameObject.SetActive(true);
            for (int index = sampleIndex + 1; index < rows.Count; index++)
            {
                rows[index].gameObject.SetActive(false);
            }
        }

        private static void SetProgress(Image progressImage, float progress)
        {
            progressImage.type = Image.Type.Filled;
            progressImage.fillMethod = Image.FillMethod.Horizontal;
            progressImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            progressImage.fillAmount = progress;
        }

        private void ShowMessage(TMP_Text message, string text, float duration, ref Coroutine routine)
        {
            StopMessage(ref routine, message);
            message.text = text;
            message.gameObject.SetActive(true);
            if (duration <= 0f)
            {
                message.gameObject.SetActive(false);
                return;
            }

            routine = StartCoroutine(HideMessage(message, duration));
        }

        private IEnumerator HideMessage(TMP_Text message, float duration)
        {
            yield return new WaitForSecondsRealtime(duration);
            message.gameObject.SetActive(false);
            if (message == spaceReachedText)
            {
                _spaceReachedMessage = null;
            }
            else if (message == staffResetText)
            {
                _staffResetMessage = null;
            }
        }

        private void StopMessage(ref Coroutine routine, TMP_Text message)
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }

            if (message != null)
            {
                message.gameObject.SetActive(false);
            }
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