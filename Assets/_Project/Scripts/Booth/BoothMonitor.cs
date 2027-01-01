using System.Collections.Generic;
using Cloudburst.Core;
using Cloudburst.Gameplay;
using Cloudburst.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cloudburst.Booth
{
    [DisallowMultipleComponent]
    public sealed class BoothMonitor : MonoBehaviour
    {
        private const int MonitorDisplayIndex = 1;
        private const int MonitorRowCount = 10;
        private const int MonitorSampleRowCount = 1;
        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;
        private const float SafeMargin = 80f;
        private const float LeaderboardLeft = 80f;
        private const float LeaderboardWidth = 880f;
        private const float RightColumnLeft = 1040f;
        private const float RightColumnWidth = 800f;
        private const float RowFirstTop = 200f;
        private const float RowVerticalStep = 72f;
        private const float RowWidth = 880f;
        private const float RowHeight = 70f;

        private static readonly Color32 Navy = new(14, 42, 82, 255);
        private static readonly Color32 White = new(255, 255, 255, 255);
        private static readonly Color32 Yellow = new(255, 200, 61, 255);
        private static readonly Color32 Blue = new(30, 144, 224, 255);
        private static readonly Color32 PanelBlue = new(22, 61, 104, 255);
        private static readonly Color32 TrackBlue = new(8, 29, 57, 255);

        [SerializeField] private LeaderboardRowView leaderboardRowPrefab;
        [SerializeField] private bool previewDisplayTwoInEditor;

        private readonly List<LeaderboardRowView> _rows = new();
        private GameManager _gameManager;
        private Canvas _canvas;
        private TMP_FontAsset _fontAsset;
        private TMP_Text _totalText;
        private TMP_Text _sessionText;
        private Image _progressFill;
        private Sprite _runtimeWhiteSprite;
        private bool _initialized;
        private bool _connected;

        private void Start()
        {
            if (!TryEnableMonitorDisplay())
            {
                return;
            }

            _gameManager = GameManager.Instance;
            if (_gameManager == null || _gameManager.Config == null)
            {
                Debug.LogError("BoothMonitor requires an active GameManager with a GameConfig.", this);
                return;
            }

            if (leaderboardRowPrefab == null)
            {
                Debug.LogError("BoothMonitor requires the LeaderboardRow prefab.", this);
                return;
            }

            CreateMonitorUi();
            _initialized = true;
            Connect();
        }

        private void OnEnable()
        {
            if (_initialized)
            {
                Connect();
            }
        }

        private void OnDisable()
        {
            Disconnect();
            if (_canvas != null)
            {
                _canvas.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_canvas != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_canvas.gameObject);
                }
                else
                {
                    DestroyImmediate(_canvas.gameObject);
                }
            }

            if (_runtimeWhiteSprite == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(_runtimeWhiteSprite);
            }
            else
            {
                DestroyImmediate(_runtimeWhiteSprite);
            }
        }

        private bool TryEnableMonitorDisplay()
        {
#if UNITY_EDITOR
            return previewDisplayTwoInEditor;
#elif UNITY_STANDALONE_WIN
            if (Display.displays.Length <= MonitorDisplayIndex)
            {
                return false;
            }

            Display.displays[MonitorDisplayIndex].Activate();
            return true;
#else
            return false;
#endif
        }

        private void Connect()
        {
            if (!_initialized || _connected || _gameManager == null)
            {
                return;
            }

            _connected = true;
            _canvas.gameObject.SetActive(true);
            _gameManager.StateChanged += OnStateChanged;
            _gameManager.AltitudeChanged += OnAltitudeChanged;
            _gameManager.DailyDataChanged += OnDailyDataChanged;

            RefreshLeaderboard(_gameManager.DailyData, _gameManager.LastSavedLeaderboardEntry);
            RefreshSessionDisplay();
        }

        private void Disconnect()
        {
            if (!_connected || _gameManager == null)
            {
                return;
            }

            _connected = false;
            _gameManager.StateChanged -= OnStateChanged;
            _gameManager.AltitudeChanged -= OnAltitudeChanged;
            _gameManager.DailyDataChanged -= OnDailyDataChanged;
        }

        private void CreateMonitorUi()
        {
            TMP_Text sampleText = leaderboardRowPrefab.GetComponentInChildren<TMP_Text>(true);
            _fontAsset = sampleText != null ? sampleText.font : null;
            _runtimeWhiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f), 1f);

            GameObject canvasObject = new("Booth Monitor Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler));
            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.targetDisplay = MonitorDisplayIndex;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform backgroundRect = CreateRect(canvasObject.transform, "Background",
                new Vector2(ReferenceWidth, ReferenceHeight), Vector2.zero);
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;
            Image background = backgroundRect.gameObject.AddComponent<Image>();
            background.sprite = _runtimeWhiteSprite;
            background.color = Navy;
            background.raycastTarget = false;

            CreateText(canvasObject.transform, "Monitor Title", "CLOUDBURST – TODAY'S TOP CLIMBERS", 52f,
                Yellow, TextAlignmentOptions.Center, new Vector2(SafeMargin, -SafeMargin),
                new Vector2(ReferenceWidth - SafeMargin * 2f, 90f));
            CreateText(canvasObject.transform, "Leaderboard Heading", "TODAY'S TOP 10", 34f, White,
                TextAlignmentOptions.Left, new Vector2(LeaderboardLeft, -150f), new Vector2(LeaderboardWidth, 42f));

            CreateLeaderboardRows(canvasObject.transform);
            CreateProgressPanel(canvasObject.transform);
            CreateSessionPanel(canvasObject.transform);
        }

        private void CreateLeaderboardRows(Transform parent)
        {
            int rowCount = MonitorRowCount + MonitorSampleRowCount;
            for (int index = 0; index < rowCount; index++)
            {
                LeaderboardRowView row = Instantiate(leaderboardRowPrefab, parent, false);
                RectTransform rowRect = row.GetComponent<RectTransform>();
                rowRect.anchorMin = new Vector2(0f, 1f);
                rowRect.anchorMax = new Vector2(0f, 1f);
                rowRect.pivot = new Vector2(0f, 1f);
                rowRect.sizeDelta = new Vector2(RowWidth, RowHeight);
                rowRect.anchoredPosition = new Vector2(LeaderboardLeft, -RowFirstTop - index * RowVerticalStep);
                rowRect.localScale = Vector3.one;
                row.gameObject.SetActive(false);
                _rows.Add(row);
            }
        }

        private void CreateProgressPanel(Transform parent)
        {
            CreateText(parent, "Progress Heading", "BOOTH PROGRESS", 38f, Yellow, TextAlignmentOptions.Left,
                new Vector2(RightColumnLeft, -180f), new Vector2(RightColumnWidth, 55f));
            _totalText = CreateText(parent, "Booth Total", string.Empty, 36f, White, TextAlignmentOptions.Left,
                new Vector2(RightColumnLeft, -250f), new Vector2(RightColumnWidth, 72f));

            Image track = CreateImage(parent, "Progress Track", TrackBlue, new Vector2(RightColumnLeft, -350f),
                new Vector2(RightColumnWidth, 58f));
            track.sprite = _runtimeWhiteSprite;
            RectTransform fillRect = CreateRect(track.transform, "Progress Fill", Vector2.zero, Vector2.zero);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(7f, 7f);
            fillRect.offsetMax = new Vector2(-7f, -7f);
            _progressFill = fillRect.gameObject.AddComponent<Image>();
            _progressFill.sprite = _runtimeWhiteSprite;
            _progressFill.color = Blue;
            _progressFill.type = Image.Type.Filled;
            _progressFill.fillMethod = Image.FillMethod.Horizontal;
            _progressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _progressFill.fillAmount = 0f;
            _progressFill.raycastTarget = false;
        }

        private void CreateSessionPanel(Transform parent)
        {
            Image panel = CreateImage(parent, "Session Panel", PanelBlue, new Vector2(RightColumnLeft, -470f),
                new Vector2(RightColumnWidth, 500f));
            panel.sprite = _runtimeWhiteSprite;
            panel.raycastTarget = false;
            CreateText(parent, "Now Playing Heading", "NOW PLAYING", 42f, Yellow,
                TextAlignmentOptions.Center, new Vector2(RightColumnLeft + 40f, -520f),
                new Vector2(RightColumnWidth - 80f, 60f));
            _sessionText = CreateText(parent, "Session Status", "Next climber: touch the screen!", 48f, White,
                TextAlignmentOptions.Center, new Vector2(RightColumnLeft + 40f, -615f),
                new Vector2(RightColumnWidth - 80f, 300f));
        }

        private void OnStateChanged(GameState state)
        {
            RefreshSessionDisplay();
        }

        private void OnAltitudeChanged(int altitude)
        {
            RefreshSessionDisplay();
        }

        private void OnDailyDataChanged(DailyLeaderboardData data, LeaderboardEntry highlightedEntry)
        {
            RefreshLeaderboard(data, highlightedEntry);
        }

        private void RefreshSessionDisplay()
        {
            if (_sessionText == null || _gameManager == null)
            {
                return;
            }

            if (_gameManager.State != GameState.Playing)
            {
                _sessionText.text = "Next climber: touch the screen!";
                return;
            }

            GameConfig config = _gameManager.Config;
            string zone = AltitudeVisualRules.GetZoneLabel(AltitudeVisualRules.GetZone(
                _gameManager.Altitude,
                config.StratosphereAltitude,
                config.NearSpaceAltitude));
            _sessionText.text = $"Altitude: {_gameManager.Altitude:N0} m\nZone: {zone}";
        }

        private void RefreshLeaderboard(DailyLeaderboardData data, LeaderboardEntry highlightedEntry)
        {
            if (data == null || _gameManager == null || _totalText == null)
            {
                return;
            }

            GameConfig config = _gameManager.Config;
            float totalKilometres = data.BoothTotalAltitude / (float)DailyLeaderboardRules.MetersPerKilometre;
            _totalText.text = $"Booth today: {totalKilometres:0.0} km / {config.BoothGoalKm:0.#} km to space";
            _progressFill.fillAmount = Mathf.Clamp01(data.BoothTotalAltitude / (float)config.BoothGoalAltitude);

            int entryCount = Mathf.Min(MonitorRowCount, data.Entries.Count);
            int highlightedIndex = BoothMonitorRules.SelectNewestVisibleEntryIndex(
                data.Entries, entryCount, highlightedEntry);
            for (int index = 0; index < entryCount; index++)
            {
                LeaderboardEntry entry = data.Entries[index];
                _rows[index].Set(entry.Initials, entry.Altitude, entry.Time, index == highlightedIndex);
                _rows[index].gameObject.SetActive(true);
            }

            int sampleIndex = entryCount;
            _rows[sampleIndex].Set("DEV (sample)", config.DeveloperBestAltitude, "SAMPLE", false);
            _rows[sampleIndex].gameObject.SetActive(true);
            for (int index = sampleIndex + MonitorSampleRowCount; index < _rows.Count; index++)
            {
                _rows[index].gameObject.SetActive(false);
            }
        }

        private TMP_Text CreateText(Transform parent, string objectName, string text, float fontSize, Color color,
            TextAlignmentOptions alignment, Vector2 position, Vector2 size)
        {
            RectTransform rect = CreateRect(parent, objectName, size, position);
            TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = _fontAsset;
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = alignment;
            label.enableWordWrapping = false;
            label.raycastTarget = false;
            return label;
        }

        private static Image CreateImage(Transform parent, string objectName, Color color, Vector2 position,
            Vector2 size)
        {
            RectTransform rect = CreateRect(parent, objectName, size, position);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform CreateRect(Transform parent, string objectName, Vector2 size, Vector2 position)
        {
            GameObject rectObject = new(objectName, typeof(RectTransform));
            RectTransform rect = rectObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }
    }
}