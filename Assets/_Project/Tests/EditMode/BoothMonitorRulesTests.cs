using System.Collections.Generic;
using System.Reflection;
using Cloudburst.Booth;
using Cloudburst.Core;
using Cloudburst.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Cloudburst.Tests
{
    public sealed class BoothMonitorRulesTests
    {
        [Test]
        public void SelectNewestVisibleEntryIndex_PrefersExactEntryWithinSameMinuteTie()
        {
            var first = new LeaderboardEntry("AAA", 1200, "11:24");
            var newest = new LeaderboardEntry("BBB", 1100, "11:24");
            var entries = new[] { first, newest };

            int index = BoothMonitorRules.SelectNewestVisibleEntryIndex(entries, entries.Length, newest);

            Assert.That(index, Is.EqualTo(1));
        }

        [Test]
        public void SelectNewestVisibleEntryIndex_UsesLatestSavedTimeWhenPreferredEntryIsMissing()
        {
            var entries = new[]
            {
                new LeaderboardEntry("AAA", 1800, "09:15"),
                new LeaderboardEntry("BBB", 1700, "14:40"),
                new LeaderboardEntry("CCC", 1600, "12:05")
            };

            int index = BoothMonitorRules.SelectNewestVisibleEntryIndex(entries, 20, null);

            Assert.That(index, Is.EqualTo(1));
        }

        [Test]
        public void SelectNewestVisibleEntryIndex_IgnoresHiddenEntriesAndHiddenPreferredEntry()
        {
            var hiddenPreferred = new LeaderboardEntry("CCC", 1600, "23:59");
            var entries = new[]
            {
                new LeaderboardEntry("AAA", 1800, "09:15"),
                new LeaderboardEntry("BBB", 1700, "14:40"),
                hiddenPreferred
            };

            int index = BoothMonitorRules.SelectNewestVisibleEntryIndex(entries, 2, hiddenPreferred);

            Assert.That(index, Is.EqualTo(1));
        }

        [Test]
        public void SelectNewestVisibleEntryIndex_ReturnsMinusOneWhenNoEntryIsVisible()
        {
            Assert.That(BoothMonitorRules.SelectNewestVisibleEntryIndex(null, 10, null), Is.EqualTo(-1));
            Assert.That(BoothMonitorRules.SelectNewestVisibleEntryIndex(
                new[] { new LeaderboardEntry("AAA", 100, "10:00") }, 0, null), Is.EqualTo(-1));
        }
    }

    public sealed class BoothMonitorUiTests
    {
        private const string LeaderboardRowPrefabPath = "Assets/_Project/Prefabs/LeaderboardRow.prefab";

        private LeaderboardRowView _rowPrefab;
        private GameObject _monitorObject;
        private GameObject _canvasObject;
        private GameObject _gameManagerObject;
        private GameObject _rowObject;
        private GameConfig _config;
        private BoothMonitor _monitor;

        [SetUp]
        public void SetUp()
        {
            _rowPrefab = AssetDatabase.LoadAssetAtPath<LeaderboardRowView>(LeaderboardRowPrefabPath);
            Assert.That(_rowPrefab, Is.Not.Null, $"Could not load prefab at '{LeaderboardRowPrefabPath}'.");

            _monitorObject = new GameObject("Booth Monitor Test");
            _monitor = _monitorObject.AddComponent<BoothMonitor>();
            SetPrivateField(_monitor, "leaderboardRowPrefab", _rowPrefab);
            InvokePrivateMethod(_monitor, "CreateMonitorUi");
            _canvasObject = GetPrivateField<Canvas>(_monitor, "_canvas").gameObject;
        }

        [TearDown]
        public void TearDown()
        {
            if (_canvasObject != null)
            {
                Object.DestroyImmediate(_canvasObject);
            }

            if (_monitorObject != null)
            {
                Object.DestroyImmediate(_monitorObject);
            }

            if (_gameManagerObject != null)
            {
                Object.DestroyImmediate(_gameManagerObject);
            }

            if (_rowObject != null)
            {
                Object.DestroyImmediate(_rowObject);
            }

            if (_config != null)
            {
                Object.DestroyImmediate(_config);
            }
        }

        [Test]
        public void CreateMonitorUi_KeepsLeaderboardAndPanelsInsideSafeAreasAndSetsProgressSprites()
        {
            List<LeaderboardRowView> rows = GetPrivateField<List<LeaderboardRowView>>(_monitor, "_rows");
            Assert.That(rows, Has.Count.EqualTo(11));
            foreach (LeaderboardRowView row in rows)
            {
                RectTransform rowRect = row.GetComponent<RectTransform>();
                Assert.That(rowRect.anchoredPosition.x, Is.GreaterThanOrEqualTo(80f));
                Assert.That(rowRect.anchoredPosition.x + rowRect.rect.width * rowRect.localScale.x,
                    Is.LessThanOrEqualTo(960f));
                Assert.That(-rowRect.anchoredPosition.y + rowRect.rect.height * rowRect.localScale.y,
                    Is.LessThanOrEqualTo(1000f));
            }

            RectTransform progressTrackRect = GetRect("Progress Track");
            RectTransform sessionPanelRect = GetRect("Session Panel");
            AssertRightColumnBounds(progressTrackRect);
            AssertRightColumnBounds(sessionPanelRect);

            Image track = progressTrackRect.GetComponent<Image>();
            Image fill = progressTrackRect.Find("Progress Fill").GetComponent<Image>();
            Assert.That(track.sprite, Is.Not.Null);
            Assert.That(fill.sprite, Is.SameAs(track.sprite));
            Assert.That(fill.type, Is.EqualTo(Image.Type.Filled));
            Assert.That(track.color, Is.EqualTo(new Color32(8, 29, 57, 255)));

            TMP_Text nowPlayingHeading = GetText("Now Playing Heading");
            Assert.That(nowPlayingHeading.text, Is.EqualTo("NOW PLAYING"));
        }

        [Test]
        public void RefreshLeaderboard_UsesKilometreGoalForProgressFraction()
        {
            _gameManagerObject = new GameObject("Inactive Test Game Manager");
            _gameManagerObject.SetActive(false);
            GameManager gameManager = _gameManagerObject.AddComponent<GameManager>();
            _config = ScriptableObject.CreateInstance<GameConfig>();
            SetPrivateField(_config, "boothGoalKm", 100f);
            SetPrivateField(gameManager, "_config", _config);
            SetPrivateField(_monitor, "_gameManager", gameManager);

            DailyLeaderboardData data = DailyLeaderboardRules.AddSessionAltitude(
                DailyLeaderboardRules.CreateEmpty("2027-01-02"), 3600, 100000).Data;
            InvokePrivateMethod(_monitor, "RefreshLeaderboard", data, null);

            Image fill = GetRect("Progress Track").Find("Progress Fill").GetComponent<Image>();
            Assert.That(fill.fillAmount, Is.EqualTo(0.036f).Within(0.0001f));
        }

        [Test]
        public void Set_HighlightedRowUsesYellowAndNavyAndRestoresOriginalTextColorsWhenReused()
        {
            LeaderboardRowView row = Object.Instantiate(_rowPrefab);
            _rowObject = row.gameObject;
            TMP_Text initials = GetPrivateField<TMP_Text>(row, "initialsText");
            TMP_Text altitude = GetPrivateField<TMP_Text>(row, "altitudeText");
            TMP_Text time = GetPrivateField<TMP_Text>(row, "timeText");
            Image highlight = GetPrivateField<Image>(row, "highlightImage");
            Color initialInitials = initials.color;
            Color initialAltitude = altitude.color;
            Color initialTime = time.color;

            row.Set("ABC", 3600, "12:34", true);

            Assert.That(highlight.enabled, Is.True);
            Assert.That(highlight.color, Is.EqualTo(new Color32(255, 200, 61, 255)));
            Assert.That(highlight.sprite, Is.Not.Null);
            Assert.That(initials.color, Is.EqualTo(new Color32(14, 42, 82, 255)));
            Assert.That(altitude.color, Is.EqualTo(new Color32(14, 42, 82, 255)));
            Assert.That(time.color, Is.EqualTo(new Color32(14, 42, 82, 255)));

            row.Set("DEF", 1800, "12:35", false);

            Assert.That(highlight.enabled, Is.False);
            Assert.That(initials.color, Is.EqualTo(initialInitials));
            Assert.That(altitude.color, Is.EqualTo(initialAltitude));
            Assert.That(time.color, Is.EqualTo(initialTime));

        }

        private RectTransform GetRect(string objectName)
        {
            return _canvasObject.transform.Find(objectName).GetComponent<RectTransform>();
        }

        private TMP_Text GetText(string objectName)
        {
            return _canvasObject.transform.Find(objectName).GetComponent<TMP_Text>();
        }

        private static void AssertRightColumnBounds(RectTransform rect)
        {
            Assert.That(rect.anchoredPosition.x, Is.GreaterThanOrEqualTo(1040f));
            Assert.That(rect.anchoredPosition.x + rect.rect.width * rect.localScale.x,
                Is.LessThanOrEqualTo(1840f));
            Assert.That(-rect.anchoredPosition.y + rect.rect.height * rect.localScale.y,
                Is.LessThanOrEqualTo(1000f));
        }

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Could not find field '{fieldName}'.");
            return (T)field.GetValue(target);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Could not find field '{fieldName}'.");
            field.SetValue(target, value);
        }

        private static void InvokePrivateMethod(object target, string methodName, params object[] arguments)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, $"Could not find method '{methodName}'.");
            method.Invoke(target, arguments);
        }
    }
}