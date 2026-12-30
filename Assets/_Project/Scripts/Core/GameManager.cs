using System;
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
        private static GameManager _instance;

        [SerializeField] private CloudSpawner cloudSpawner;

        private GameConfig _config;
        private BoothTiming _boothTiming;
        private GameState _state = GameState.Ready;
        private float _timeRemaining;
        private int _displayedTimeSeconds;
        private int _altitude;
        private int _bestAltitudeThisRun;
        private bool _hasCompletedSession;

        public static GameManager Instance => _instance;
        public GameConfig Config => _config;
        public GameState State => _state;
        public float TimeRemaining => _timeRemaining;
        public int Altitude => _altitude;
        public bool LastSessionWasNewRecord { get; private set; }
        public int BestAltitudeThisRun => _bestAltitudeThisRun;
        public bool IsPlaying => _state == GameState.Playing;
        public float CloudPlaneZ => cloudSpawner != null ? cloudSpawner.CloudPlaneZ : 0f;

        public event Action<GameState> StateChanged;
        public event Action<float> TimeRemainingChanged;
        public event Action<int> AltitudeChanged;
        public event Action<int, Vector2, bool> ScoreFeedback;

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
                Pointer pointer = Pointer.current;
                if (pointer != null && pointer.press.wasPressedThisFrame)
                {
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
                if (_boothTiming.AdvanceGameOver(Time.unscaledDeltaTime))
                {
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

            _boothTiming.ResetReady();
            _boothTiming.ResetPlaying();
            _boothTiming.ResetGameOver();
            cloudSpawner.ResetSession();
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