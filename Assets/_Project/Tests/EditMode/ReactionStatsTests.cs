using Cloudburst.Core;
using Cloudburst.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Cloudburst.Tests
{
    public sealed class ReactionStatsTests
    {
        [Test]
        public void RegisterTarget_CountsTargetsWithoutRecordingHits()
        {
            ReactionStats stats = new();

            stats.RegisterTarget();
            stats.RegisterTarget();

            Assert.That(stats.Count, Is.EqualTo(2));
            Assert.That(stats.Hits, Is.Zero);
            Assert.That(stats.AverageReactionMilliseconds, Is.Zero);
            Assert.That(stats.BestReactionMilliseconds, Is.Zero);
        }

        [Test]
        public void RecordHit_ComputesRoundedAverageAndBestReactionTime()
        {
            ReactionStats stats = new();
            stats.RegisterTarget();
            stats.RegisterTarget();
            stats.RegisterTarget();

            Assert.That(stats.RecordHit(0.312f), Is.True);
            Assert.That(stats.RecordHit(0.240f), Is.True);
            Assert.That(stats.Hits, Is.EqualTo(2));
            Assert.That(stats.AverageReactionMilliseconds, Is.EqualTo(276));
            Assert.That(stats.BestReactionMilliseconds, Is.EqualTo(240));
        }

        [Test]
        public void RecordHit_DoesNotAllowMoreHitsThanSpawnedTargets()
        {
            ReactionStats stats = new();
            stats.RegisterTarget();

            Assert.That(stats.RecordHit(0.2f), Is.True);
            Assert.That(stats.RecordHit(0.1f), Is.False);
            Assert.That(stats.Hits, Is.EqualTo(1));
        }

        [Test]
        public void Reset_ClearsAllReactionValues()
        {
            ReactionStats stats = new();
            stats.RegisterTarget();
            stats.RecordHit(0.2f);

            stats.Reset();

            Assert.That(stats.Count, Is.Zero);
            Assert.That(stats.Hits, Is.Zero);
            Assert.That(stats.AverageReactionMilliseconds, Is.Zero);
            Assert.That(stats.BestReactionMilliseconds, Is.Zero);
        }

        [Test]
        public void LightningTargetRules_CheckSafeAreaSeparationAndMilliseconds()
        {
            Assert.That(LightningTargetRules.IsInsideSafeArea(0.5f, 0.5f, 0.1f, 0.9f, 0.2f, 0.8f), Is.True);
            Assert.That(LightningTargetRules.IsInsideSafeArea(0.95f, 0.5f, 0.1f, 0.9f, 0.2f, 0.8f), Is.False);
            Assert.That(LightningTargetRules.IsSeparated(0f, 0f, 1f, 0f, 1f), Is.True);
            Assert.That(LightningTargetRules.IsSeparated(0f, 0f, 0.5f, 0f, 1f), Is.False);
            Assert.That(LightningTargetRules.ToReactionMilliseconds(0.3124f), Is.EqualTo(312));
            Assert.That(LightningTargetRules.ToReactionMilliseconds(-1f), Is.Zero);
        }

        [Test]
        public void LightningTargetRules_GetBounceOffsetFollowsConfiguredSineWave()
        {
            Assert.That(LightningTargetRules.GetBounceOffset(0.25f, 0.2f, 1f), Is.EqualTo(0.2f).Within(0.0001f));
            Assert.That(LightningTargetRules.GetBounceOffset(0.5f, 0.2f, 1f), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(LightningTargetRules.GetBounceOffset(0.25f, 0.2f, 0f), Is.Zero);
        }

        [Test]
        public void GameConfig_LightningTargetPromptUsesRequiredColors()
        {
            GameConfig config = ScriptableObject.CreateInstance<GameConfig>();
            try
            {
                Assert.That(config.LightningTargetPromptColor, Is.EqualTo((Color)new Color32(255, 200, 61, 255)));
                Assert.That(config.LightningTargetPromptOutlineColor, Is.EqualTo((Color)new Color32(14, 42, 82, 255)));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}