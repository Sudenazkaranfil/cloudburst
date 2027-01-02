using System;
using System.Globalization;
using Cloudburst.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cloudburst.Core
{
    public enum GameState
    {
        Ready,
        Playing,
        GameOver
    }

    public sealed class GameManager : MonoBehaviour
    {
        private const string DailyStorageKeyPrefix = "Cloudburst.Daily.";

        private static GameManager _instance;

        [SerializeField] private CloudSpawner cloudSpawner;

        private GameConfig _config;
        private BoothTiming _boothTiming;
        private readonly ReactionStats _reactionStats = new();
        private GameState _state = GameState.Ready;
        private float _timeRemaining;
        private int _displayedTimeSeconds;
        private int _altitude;
        private int _bestAltitudeThisRun;
        private bool _hasCompletedSession;
        private DailyLeaderboardData _dailyData;
        private string _currentDate;
        private bool _hasPendingInitials;
        private string _pendingInitialsDate;
        private string _pendingInitialsTime;
        private int _pendingInitialsAltitude;
        private string _pendingInitials = LeaderboardRules.DefaultInitials;
        private bool _staffResetPending;
        private float _staffResetElapsed;

        public static GameManager Instance => _instance;
        public GameConfig Config => _config;
        public GameState State => _state;
        public float TimeRemaining => _timeRemaining;
        public int Altitude => _altitude;
        public ReactionStats ReactionStats => _reactionStats;
        public bool LastSessionWasNewRecord { get; private set; }
        public int BestAltitudeThisRun => _bestAltitudeThisRun;
        public bool IsPlaying => _state == GameState.Playing;
        public float CloudPlaneZ => cloudSpawner != null ? cloudSpawner.CloudPlaneZ : 0f;
        public DailyLeaderboardData DailyData => _dailyData;
        public bool HasPendingInitials => _hasPendingInitials;
        public string PendingInitials => _pendingInitials;
        public LeaderboardEntry LastSavedLeaderboardEntry { get; private set; }

        public event Action<GameState> StateChanged;
        public event Action<float> TimeRemainingChanged;
        public event Action<int> AltitudeChanged;
        public event Action<int, Vector2, bool> ScoreFeedback;
        public event Action<ReactionStats> ReactionStatsChanged;
        public event Action<Vector2, bool> LightningTargetHit;
        public event Action<DailyLeaderboardData, LeaderboardEntry> DailyDataChanged;
        public event Action SpaceReached;
        public event Action StaffResetConfirmed;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Debug.LogError("Only one GameManager may exist in a scene.", this);
                enabled = false;
                return;
            }

            _instance = this;

            if (cloudSpawner == null || cloudSpawner.Config == null)
            {
                Debug.LogError("GameManager requires a CloudSpawner with a GameConfig.", this);
                _instance = null;
                enabled = false;
                return;
            }

            _config = cloudSpawner.Config;
            _boothTiming = new BoothTiming(_config.AttractDelay, _config.IdleTimeout, _config.GameOverTimeout);
            _timeRemaining = _config.SessionDuration;
            _displayedTimeSeconds = Mathf.CeilToInt(_timeRemaining);
            _currentDate = GetLocalDate();
            _dailyData = LoadDailyData(_currentDate);
        }

        private void OnEnable()
        {
            if (cloudSpawner == null)
            {
                return;
            }

            cloudSpawner.CloudsMerged += OnCloudsMerged;
            cloudSpawner.StormScored += OnStormScored;
            cloudSpawner.FlightLineCrossed += OnFlightLineCrossed;
        }

        private void OnDisable()
        {
            if (cloudSpawner == null)
            {
                return;
            }

            cloudSpawner.CloudsMerged -= OnCloudsMerged;
            cloudSpawner.StormScored -= OnStormScored;
            cloudSpawner.FlightLineCrossed -= OnFlightLineCrossed;
        }

        private void Start()
        {
            if (_config == null)
            {
                return;
            }

            cloudSpawner.ResetSession();
            PublishInitialValues();
        }

        private void Update()
        {
            if (_state == GameState.Ready)
            {
                RefreshDailyData();
                Pointer pointer = Pointer.current;
                if (_staffResetPending)
                {
                    AdvanceStaffReset(pointer);
                    _boothTiming.AdvanceReady(Time.unscaledDeltaTime, HasPointerInput(pointer));
                    return;
                }

                if (pointer != null && pointer.press.wasPressedThisFrame)
                {
                    if (IsInStaffResetCorner(pointer.position.ReadValue()))
                    {
                        _staffResetPending = true;
                        _staffResetElapsed = 0f;
                        _boothTiming.ResetReady();
                        return;
                    }

                    StartNewSession();
                    return;
                }

                bool hasPointerInput = HasPointerInput(pointer);
                if (_boothTiming.AdvanceReady(Time.unscaledDeltaTime, hasPointerInput) && !cloudSpawner.IsDemo)
                {
                    cloudSpawner.BeginDemo();
                }

                return;
            }

            if (_state == GameState.GameOver)
            {
                RefreshDailyData();
                if (_boothTiming.AdvanceGameOver(Time.unscaledDeltaTime))
                {
                    FinalizePendingInitials();
                    ReturnToReady();
                }

                return;
            }

            Pointer playingPointer = Pointer.current;
            if (_boothTiming.AdvancePlaying(Time.unscaledDeltaTime, HasPointerInput(playingPointer)))
            {
                ReturnToReady();
                return;
            }

            _timeRemaining = SessionRules.AdvanceTime(_timeRemaining, Time.deltaTime);
            int displayedSeconds = Mathf.CeilToInt(_timeRemaining);
            if (displayedSeconds != _displayedTimeSeconds)
            {
                _displayedTimeSeconds = displayedSeconds;
                TimeRemainingChanged?.Invoke(_timeRemaining);
            }

            float progress = SessionRules.GetProgress(_config.SessionDuration, _timeRemaining);
            cloudSpawner.SetDifficulty(
                DifficultyCurve.EvaluateSpawnInterval(_config.SpawnIntervalStart, _config.SpawnIntervalEnd, progress),
                DifficultyCurve.EvaluateSinkSpeed(_config.SinkSpeedStart, _config.SinkSpeedEnd, progress));

            if (_timeRemaining <= 0f)
            {
                FinishSession();
            }
        }

        public void StartNewSession()
        {
            if (_config == null || _state == GameState.Playing)
            {
                return;
            }

            FinalizePendingInitials();
            _boothTiming.ResetReady();
            _boothTiming.ResetPlaying();
            _boothTiming.ResetGameOver();
            cloudSpawner.ResetSession();
            _reactionStats.Reset();
            ReactionStatsChanged?.Invoke(_reactionStats);
            _altitude = 0;
            LastSessionWasNewRecord = false;
            _timeRemaining = _config.SessionDuration;
            _displayedTimeSeconds = Mathf.CeilToInt(_timeRemaining);
            cloudSpawner.SetDifficulty(_config.SpawnIntervalStart, _config.SinkSpeedStart);
            cloudSpawner.BeginSession();

            AltitudeChanged?.Invoke(_altitude);
            TimeRemainingChanged?.Invoke(_timeRemaining);
            ChangeState(GameState.Playing);
        }

        private void FinishSession()
        {
            _timeRemaining = 0f;
            _displayedTimeSeconds = 0;
            TimeRemainingChanged?.Invoke(_timeRemaining);
            cloudSpawner.EndSession();
            LastSessionWasNewRecord = SessionRecordRules.IsNewRecord(
                _altitude,
                _bestAltitudeThisRun,
                _hasCompletedSession);
            if (LastSessionWasNewRecord)
            {
                _bestAltitudeThisRun = _altitude;
            }

            _hasCompletedSession = true;
            RecordCompletedSession();
            _boothTiming.ResetGameOver();
            ChangeState(GameState.GameOver);
        }

        private void ReturnToReady()
        {
            cloudSpawner.ResetSession();
            _altitude = 0;
            LastSessionWasNewRecord = false;
            _timeRemaining = _config.SessionDuration;
            _displayedTimeSeconds = Mathf.CeilToInt(_timeRemaining);
            _boothTiming.ResetReady();
            _boothTiming.ResetPlaying();
            _boothTiming.ResetGameOver();

            AltitudeChanged?.Invoke(_altitude);
            TimeRemainingChanged?.Invoke(_timeRemaining);
            ChangeState(GameState.Ready);
        }

        public void SetPendingInitials(string initials)
        {
            if (_hasPendingInitials && LeaderboardRules.HasValidInitials(initials))
            {
                _pendingInitials = initials;
            }
        }

        public void RegisterLightningTargetSpawned(bool isDemo)
        {
            if (isDemo || _state != GameState.Playing)
            {
                return;
            }

            _reactionStats.RegisterTarget();
            ReactionStatsChanged?.Invoke(_reactionStats);
        }

        public void HandleLightningTargetHit(Vector2 position, float reactionSeconds, bool isDemo)
        {
            LightningTargetHit?.Invoke(position, isDemo);
            if (isDemo || _state != GameState.Playing || !_reactionStats.RecordHit(reactionSeconds))
            {
                return;
            }

            ReactionStatsChanged?.Invoke(_reactionStats);
            int newAltitude = ScoreRules.AddTargetBonus(_altitude, _config.LightningTargetBonus);
            int gainedAltitude = newAltitude - _altitude;
            SetAltitude(newAltitude);
            if (gainedAltitude > 0)
            {
                ScoreFeedback?.Invoke(gainedAltitude, position, false);
            }
        }

        public void ConfirmPendingInitials()
        {
            FinalizePendingInitials();
        }

        private void RecordCompletedSession()
        {
            RefreshDailyData();
            string completionDate = _currentDate;
            DailySessionResult result = DailyLeaderboardRules.AddSessionAltitude(
                _dailyData,
                _altitude,
                _config.BoothGoalAltitude);
            _dailyData = result.Data;
            SaveDailyData(_dailyData);
            LastSavedLeaderboardEntry = null;
            DailyDataChanged?.Invoke(_dailyData, LastSavedLeaderboardEntry);
            if (result.ReachedSpace)
            {
                SpaceReached?.Invoke();
            }

            if (LeaderboardRules.Qualifies(_altitude, _dailyData.Entries, _config.LeaderboardCapacity))
            {
                _hasPendingInitials = true;
                _pendingInitialsDate = completionDate;
                _pendingInitialsTime = DateTime.Now.ToString("HH:mm", CultureInfo.InvariantCulture);
                _pendingInitialsAltitude = _altitude;
                _pendingInitials = LeaderboardRules.DefaultInitials;
            }
        }

        private void FinalizePendingInitials()
        {
            if (!_hasPendingInitials)
            {
                return;
            }

            var entry = new LeaderboardEntry(_pendingInitials, _pendingInitialsAltitude, _pendingInitialsTime);
            DailyLeaderboardData pendingData = string.Equals(_pendingInitialsDate, _currentDate, StringComparison.Ordinal)
                ? _dailyData
                : LoadDailyData(_pendingInitialsDate);
            DailyLeaderboardData updatedData = LeaderboardRules.AddEntry(pendingData, entry, _config.LeaderboardCapacity);
            SaveDailyData(updatedData);
            _hasPendingInitials = false;
            _pendingInitialsDate = null;
            _pendingInitialsTime = null;
            _pendingInitialsAltitude = 0;
            _pendingInitials = LeaderboardRules.DefaultInitials;

            RefreshDailyData();
            LastSavedLeaderboardEntry = null;
            if (string.Equals(updatedData.Date, _currentDate, StringComparison.Ordinal))
            {
                for (int index = 0; index < updatedData.Entries.Count; index++)
                {
                    if (object.ReferenceEquals(updatedData.Entries[index], entry))
                    {
                        LastSavedLeaderboardEntry = entry;
                        break;
                    }
                }
            }

            DailyDataChanged?.Invoke(_dailyData, LastSavedLeaderboardEntry);
        }

        private void AdvanceStaffReset(Pointer pointer)
        {
            if (pointer == null || !pointer.press.isPressed)
            {
                _staffResetPending = false;
                _staffResetElapsed = 0f;
                return;
            }

            if (!IsInStaffResetCorner(pointer.position.ReadValue()))
            {
                _staffResetPending = false;
                _staffResetElapsed = 0f;
                return;
            }

            _staffResetElapsed += Time.unscaledDeltaTime;
            if (_staffResetElapsed < _config.StaffResetHoldDuration)
            {
                return;
            }

            _staffResetPending = false;
            _staffResetElapsed = 0f;
            ResetTodayData();
            StaffResetConfirmed?.Invoke();
        }

        private bool IsInStaffResetCorner(Vector2 position)
        {
            float cornerSize = _config.StaffResetCornerSize;
            return position.x <= cornerSize && position.y >= Screen.height - cornerSize;
        }

        private void ResetTodayData()
        {
            RefreshDailyData();
            _dailyData = DailyLeaderboardRules.Reset(_dailyData);
            LastSavedLeaderboardEntry = null;
            SaveDailyData(_dailyData);
            DailyDataChanged?.Invoke(_dailyData, null);
        }

        private void RefreshDailyData()
        {
            string date = GetLocalDate();
            if (string.Equals(date, _currentDate, StringComparison.Ordinal))
            {
                return;
            }

            _currentDate = date;
            _dailyData = LoadDailyData(_currentDate);
            LastSavedLeaderboardEntry = null;
            DailyDataChanged?.Invoke(_dailyData, LastSavedLeaderboardEntry);
        }

        private static string GetLocalDate()
        {
            return DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        private DailyLeaderboardData LoadDailyData(string date)
        {
            string json = PlayerPrefs.GetString(DailyStorageKeyPrefix + date, string.Empty);
            return DailyLeaderboardJson.Deserialize(json, date, _config.LeaderboardCapacity);
        }

        private void SaveDailyData(DailyLeaderboardData data)
        {
            PlayerPrefs.SetString(DailyStorageKeyPrefix + data.Date, DailyLeaderboardJson.Serialize(data));
            PlayerPrefs.Save();
            if (string.Equals(data.Date, _currentDate, StringComparison.Ordinal))
            {
                _dailyData = data;
            }
        }

        private void OnCloudsMerged(int resultingTier, Vector2 position)
        {
            if (_state != GameState.Playing)
            {
                return;
            }

            int newAltitude = ScoreRules.AddMergeScore(
                _altitude,
                resultingTier,
                false,
                _config.TierTwoMergeScore,
                _config.TierThreeMergeScore,
                _config.StormScorePerTier);
            int gainedAltitude = newAltitude - _altitude;
            SetAltitude(newAltitude);
            if (gainedAltitude > 0)
            {
                ScoreFeedback?.Invoke(gainedAltitude, position, false);
            }
        }

        private void OnStormScored(int resultingTier, Vector2 position)
        {
            if (_state != GameState.Playing)
            {
                return;
            }

            int newAltitude = ScoreRules.AddMergeScore(
                _altitude,
                resultingTier,
                true,
                _config.TierTwoMergeScore,
                _config.TierThreeMergeScore,
                _config.StormScorePerTier);
            int gainedAltitude = newAltitude - _altitude;
            SetAltitude(newAltitude);
            if (gainedAltitude > 0)
            {
                ScoreFeedback?.Invoke(gainedAltitude, position, false);
            }
        }

        private void OnFlightLineCrossed(int tier, Vector2 position)
        {
            if (_state != GameState.Playing)
            {
                return;
            }

            int newAltitude = ScoreRules.ApplyFlightLinePenalty(_altitude, tier, _config.FlightLinePenaltyPerTier);
            int lostAltitude = _altitude - newAltitude;
            SetAltitude(newAltitude);
            if (lostAltitude > 0)
            {
                ScoreFeedback?.Invoke(lostAltitude, position, true);
            }
        }

        private static bool HasPointerInput(Pointer pointer)
        {
            return pointer != null && (pointer.press.isPressed || pointer.press.wasPressedThisFrame ||
                                       pointer.press.wasReleasedThisFrame || pointer.delta.ReadValue() != Vector2.zero);
        }

        private void SetAltitude(int altitude)
        {
            if (altitude == _altitude)
            {
                return;
            }

            _altitude = altitude;
            AltitudeChanged?.Invoke(_altitude);
        }

        private void ChangeState(GameState state)
        {
            if (_state == state)
            {
                return;
            }

            _state = state;
            StateChanged?.Invoke(_state);
        }

        private void PublishInitialValues()
        {
            StateChanged?.Invoke(_state);
            TimeRemainingChanged?.Invoke(_timeRemaining);
            AltitudeChanged?.Invoke(_altitude);
        }
    }
}