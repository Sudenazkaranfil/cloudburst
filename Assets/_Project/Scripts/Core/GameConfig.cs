using UnityEngine;

namespace Cloudburst.Core
{
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Cloudburst/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        public const int CloudColorCount = 3;
        public const int CloudTierCount = 3;
        public const int FirstCloudTier = 1;

        public const float MinimumSpawnInterval = 0.01f;
        private const float MinimumCloudRadius = 0.01f;
        private const int MinimumStormThreshold = FirstCloudTier + 1;
        private const float MinimumSessionDuration = 0.01f;
        private const int MinimumWindIndicatorTextureSize = 8;
        private const int MinimumChargeGlowTextureSize = 8;
        private const float MinimumDemoMoveInterval = 0.01f;

        public const float InitialSpawnBottomViewportY = 1f / 3f;

        [Header("Session")]
        [SerializeField, Min(MinimumSessionDuration)] private float sessionDuration = 60f;
        [SerializeField, Min(0)] private int tierTwoMergeScore = 100;
        [SerializeField, Min(0)] private int tierThreeMergeScore = 250;
        [SerializeField, Min(0)] private int stormScorePerTier = 300;
        [SerializeField, Min(0f)] private float attractDelay = 3f;
        [SerializeField, Min(0f)] private float idleTimeout = 12f;
        [SerializeField, Min(0f)] private float gameOverTimeout = 15f;
        [SerializeField, Min(MinimumDemoMoveInterval)] private float demoMoveInterval = 1f;
        [SerializeField, Range(0f, 1f)] private float demoVolume = 0.25f;
        [SerializeField, Min(1f)] private float readyPromptFontSize = 72f;
        [SerializeField, Min(1)] private int leaderboardCapacity = 10;
        [SerializeField, Min(1)] private int gameOverLeaderboardCount = 5;
        [SerializeField, Min(1)] private int readyLeaderboardCount = 3;
        [SerializeField, Min(0)] private int developerBestAltitude = 5000;
        [SerializeField, Min(0.1f)] private float boothGoalKm = 100f;
        [SerializeField, Min(0.1f)] private float staffResetHoldDuration = 5f;
        [SerializeField, Min(1f)] private float staffResetCornerSize = 180f;
        [SerializeField, Min(0f)] private float staffResetConfirmationDuration = 2f;
        [SerializeField, Min(120f)] private float initialsButtonMinimumSize = 120f;
        [SerializeField, Min(0f)] private float spaceReachedMessageDuration = 3f;

        [Header("Flight Line")]
        [SerializeField, Range(0f, 1f)] private float flightLineViewportY = 0.15f;
        [SerializeField, Min(0)] private int flightLinePenaltyPerTier = 150;
        [SerializeField, Min(0f)] private float flightLineThickness = 3f;
        [SerializeField] private Color flightLineColor = new(1f, 1f, 1f, 0.5f);
        [SerializeField, Min(0f)] private float flightLineFlashDuration = 0.25f;
        [SerializeField] private Color flightLinePenaltyFlashColor = Color.red;

        [Header("Spawning")]
        [SerializeField, Min(MinimumSpawnInterval)] private float spawnInterval = 0.9f;
        [SerializeField, Min(MinimumSpawnInterval)] private float spawnIntervalEnd = 0.45f;
        [SerializeField, Min(1)] private int pooledCloudCount = 40;
        [SerializeField, Min(0)] private int initialCloudCount = 6;
        [SerializeField, Min(0f)] private float initialCloudClearance = 0.15f;
        [SerializeField, Min(1)] private int spawnPositionAttempts = 6;

        [Header("Clouds")]
        [SerializeField] private Color firstCloudColor = new(1f, 1f, 1f);
        [SerializeField] private Color secondCloudColor = new Color32(158, 216, 255, 255);
        [SerializeField] private Color thirdCloudColor = new Color32(30, 144, 224, 255);
        [SerializeField] private Sprite[] tierSprites = new Sprite[CloudTierCount];
        [SerializeField, Min(MinimumCloudRadius)] private float[] cloudRadiiPerTier = { 0.45f, 0.65f, 0.85f };
        [SerializeField, Min(0f)] private float sinkSpeed = 0.25f;
        [SerializeField, Min(0f)] private float sinkSpeedEnd = 1.5f;
        [SerializeField, Min(0f)] private float sinkVelocityResponse = 0.5f;
        [SerializeField, Min(0.01f)] private float maxCloudSpeed = 8f;
        [SerializeField, Min(0f)] private float linearDrag = 0.1f;
        [SerializeField, Range(0f, 1f)] private float cloudScreenEdgeBounce = 0.45f;
        [SerializeField, Min(1f)] private float chargedGlowScale = 1.35f;
        [SerializeField, Range(0f, 1f)] private float chargedGlowAlpha = 0.7f;
        [SerializeField, Min(MinimumChargeGlowTextureSize)] private int chargedGlowTextureSize = 64;

        [Header("Visuals")]
        [SerializeField, Min(0)] private int stratosphereAltitude = 1500;
        [SerializeField, Min(1)] private int nearSpaceAltitude = 4000;
        [SerializeField] private Gradient skyGradient = CreateDefaultSkyGradient();
        [SerializeField, Min(1)] private int starFadeInAltitudeRange = 1500;
        [SerializeField, Min(0)] private int starCount = 80;
        [SerializeField, Min(0.001f)] private float starSize = 0.035f;
        [SerializeField, Range(0f, 1f)] private float starMaximumAlpha = 0.85f;
        [SerializeField, Range(0f, 1f)] private float starVerticalStep = 0.618034f;
        [SerializeField] private int starSortingOrder = -10;
        [SerializeField, Range(0f, 1f)] private float jetBelowFlightLineViewportOffset = 0.035f;
        [SerializeField, Min(0.001f)] private float jetScale = 0.13f;
        [SerializeField, Min(0f)] private float jetBobAmplitude = 0.04f;
        [SerializeField, Min(0f)] private float jetBobFrequency = 1.2f;
        [SerializeField, Min(0.01f)] private float jetContrailDuration = 0.8f;
        [SerializeField, Min(0f)] private float jetContrailWidth = 0.045f;
        [SerializeField, Min(0)] private int jetSortingOrder = 10;
        [SerializeField, Min(0)] private int jetContrailSortingOrder = 9;

        [Header("Wind")]
        [SerializeField, Min(0f)] private float windRadius = 3f;
        [SerializeField, Min(0f)] private float windStrength = 8f;
        [SerializeField, Min(0f)] private float minimumWindStrength = 2f;
        [SerializeField, Min(0.01f)] private float maximumWindInputSpeed = 8f;
        [SerializeField, Min(0f)] private float minimumWindInputSpeed = 0.05f;
        [SerializeField, Min(0f)] private float windSmoothingTime = 0.08f;
        [SerializeField, Min(MinimumWindIndicatorTextureSize)] private int windIndicatorTextureSize = 64;
        [SerializeField, Range(0f, 1f)] private float windIndicatorAlpha = 0.22f;
        [SerializeField] private int windIndicatorSortingOrder = 10;

        [Header("Score Feedback")]
        [SerializeField, Min(1)] private int scoreTextPoolSize = 12;
        [SerializeField, Min(0f)] private float scoreTextDuration = 0.8f;
        [SerializeField, Min(0f)] private float scoreTextRiseSpeed = 1f;
        [SerializeField, Min(0f)] private float scoreTextOffset = 0.5f;
        [SerializeField] private Color scoreTextColor = Color.white;
        [SerializeField] private Color penaltyTextColor = Color.red;

        [Header("Merging and Storms")]
        [SerializeField, Min(MinimumStormThreshold)] private int stormThreshold = 4;
        [SerializeField, Min(0f)] private float chargeDuration = 1.5f;
        [SerializeField, Min(0f)] private float stormRadius = 2.5f;
        [SerializeField, Min(0f)] private float stormForce = 8f;
        [SerializeField, Min(1f)] private float popScale = 1.2f;
        [SerializeField, Min(0f)] private float popDuration = 0.15f;
        [SerializeField, Min(0f)] private float flashDuration = 0.25f;

        [Header("Game Feel")]
        [SerializeField, Min(1)] private int feedbackParticlePoolSize = 12;
        [SerializeField] private Material feedbackParticleMaterial;
        [SerializeField, Min(0)] private int mergeParticleBaseCount = 10;
        [SerializeField, Min(0)] private int mergeParticleCountPerTier = 6;
        [SerializeField, Min(0f)] private float mergeParticleBaseSize = 0.1f;
        [SerializeField, Min(0f)] private float mergeParticleSizePerTier = 0.04f;
        [SerializeField, Min(0.01f)] private float feedbackParticleLifetime = 0.45f;
        [SerializeField, Min(0f)] private float feedbackParticleSpeed = 2.5f;
        [SerializeField, Min(0)] private int stormParticleBonusCount = 12;
        [SerializeField, Min(0f)] private float stormParticleBonusSize = 0.1f;
        [SerializeField] private Color stormLightningColor = new(0.8f, 0.92f, 1f);
        [SerializeField] private Material lightningMaterial;
        [SerializeField, Min(2)] private int lightningSegmentCount = 12;
        [SerializeField, Min(0f)] private float lightningJitter = 0.2f;
        [SerializeField, Min(0f)] private float lightningDuration = 0.2f;
        [SerializeField, Min(0.001f)] private float lightningFlickerInterval = 0.025f;
        [SerializeField, Min(0f)] private float lightningWidth = 0.1f;
        [SerializeField] private int lightningSortingOrder = 20;
        [SerializeField, Range(0f, 1f)] private float stormCameraTrauma = 0.75f;
        [SerializeField, Range(0f, 1f)] private float penaltyCameraTrauma = 0.15f;
        [SerializeField, Min(0f)] private float cameraTraumaDecay = 1.5f;
        [SerializeField, Min(0f)] private float cameraShakeMaximumOffset = 0.12f;
        [SerializeField, Min(1)] private int pooledAudioSourceCount = 5;
        [SerializeField, Range(0f, 1f)] private float masterVolume = 1f;
        [SerializeField] private AudioClip mergePopClip;
        [SerializeField] private AudioClip stormThunderClip;
        [SerializeField] private AudioClip penaltyClip;
        [SerializeField] private AudioClip startChimeClip;
        [SerializeField] private AudioClip endChimeClip;
        [SerializeField] private AudioClip windLoopClip;
        [SerializeField, Min(0f)] private float mergePitch = 1f;
        [SerializeField, Min(0f)] private float mergePitchPerTier = 0.06f;
        [SerializeField, Min(0f)] private float mergePitchVariation = 0.03f;
        [SerializeField, Range(0f, 1f)] private float windLoopMaximumVolume = 0.45f;
        [SerializeField, Min(0f)] private float windVolumeFadeSpeed = 2.5f;
        [SerializeField, Min(0f)] private float newRecordBounceDuration = 0.35f;
        [SerializeField, Min(1f)] private float newRecordBounceScale = 1.25f;
        [SerializeField, Min(0.01f)] private float readyPromptPulsePeriod = 1.2f;
        [SerializeField, Min(1f)] private float readyPromptPulseScale = 1.08f;

        [Header("Lightning Targets")]
        [SerializeField] private Sprite lightningTargetSprite;
        [SerializeField] private AudioClip lightningTargetZapClip;
        [SerializeField, Min(1)] private int lightningTargetMinimumCount = 1;
        [SerializeField, Min(1)] private int lightningTargetMaximumCount = 3;
        [SerializeField, Min(0.01f)] private float lightningTargetLifetime = 1.2f;
        [SerializeField, Min(0)] private int lightningTargetBonus = 200;
        [SerializeField, Min(1)] private int pooledLightningTargetCount = 12;
        [SerializeField, Min(1)] private int lightningTargetPlacementAttempts = 12;
        [SerializeField, Range(0f, 0.5f)] private float lightningTargetMinimumViewportX = 0.12f;
        [SerializeField, Range(0.5f, 1f)] private float lightningTargetMaximumViewportX = 0.88f;
        [SerializeField, Range(0f, 0.5f)] private float lightningTargetMinimumViewportY = 0.2f;
        [SerializeField, Range(0.5f, 1f)] private float lightningTargetMaximumViewportY = 0.84f;
        [SerializeField, Min(0f)] private float lightningTargetCloudClearance = 0.35f;
        [SerializeField, Min(0f)] private float lightningTargetMinimumSeparation = 1.5f;
        [SerializeField, Min(0.01f)] private float lightningTargetTapRadius = 0.55f;
        [SerializeField, Min(0.01f)] private float lightningTargetRingRadius = 0.85f;
        [SerializeField, Range(0.001f, 1f)] private float lightningTargetRingThickness = 0.08f;
        [SerializeField, Min(0f)] private float lightningTargetFadeDuration = 0.25f;
        [SerializeField, Min(0.01f)] private float lightningTargetSpriteScale = 0.5f;
        [SerializeField, Min(8)] private int lightningTargetRingTextureSize = 64;
        [SerializeField] private Color lightningTargetRingColor = new(0.65f, 0.92f, 1f, 1f);
        [SerializeField, Min(0.01f)] private float lightningTargetPromptFontSize = 1.2f;
        [SerializeField, Min(0f)] private float lightningTargetPromptVerticalOffset = 0.75f;
        [SerializeField, Min(0f)] private float lightningTargetPromptBounceAmplitude = 0.08f;
        [SerializeField, Min(0.01f)] private float lightningTargetPromptBouncePeriod = 0.55f;
        [SerializeField, Range(0f, 1f)] private float lightningTargetPromptOutlineWidth = 0.2f;
        [SerializeField] private Color lightningTargetPromptColor = new Color32(255, 200, 61, 255);
        [SerializeField] private Color lightningTargetPromptOutlineColor = new Color32(14, 42, 82, 255);
        [SerializeField] private int lightningTargetPromptSortingOrder = 31;
        [SerializeField] private int lightningTargetSortingOrder = 30;
        [SerializeField] private int lightningTargetRingSortingOrder = 29;
        [SerializeField, Min(0f)] private float demoLightningTargetTapDelayMinimum = 0.3f;
        [SerializeField, Min(0f)] private float demoLightningTargetTapDelayMaximum = 0.6f;
        [SerializeField, Range(0f, 1f)] private float demoLightningTargetTapChance = 0.6f;
        [SerializeField, Min(0)] private int lightningTargetBurstParticleCount = 6;
        [SerializeField, Min(0f)] private float lightningTargetBurstParticleSize = 0.07f;

        public float SessionDuration => Mathf.Max(sessionDuration, MinimumSessionDuration);
        public int TierTwoMergeScore => Mathf.Max(tierTwoMergeScore, 0);
        public int TierThreeMergeScore => Mathf.Max(tierThreeMergeScore, 0);
        public int StormScorePerTier => Mathf.Max(stormScorePerTier, 0);
        public float AttractDelay => Mathf.Max(attractDelay, 0f);
        public float IdleTimeout => Mathf.Max(idleTimeout, 0f);
        public float GameOverTimeout => Mathf.Max(gameOverTimeout, 0f);
        public float DemoMoveInterval => Mathf.Max(demoMoveInterval, MinimumDemoMoveInterval);
        public float DemoVolume => Mathf.Clamp01(demoVolume);
        public float ReadyPromptFontSize => Mathf.Max(readyPromptFontSize, 1f);
        public int LeaderboardCapacity => Mathf.Max(leaderboardCapacity, 1);
        public int GameOverLeaderboardCount => Mathf.Clamp(gameOverLeaderboardCount, 1, LeaderboardCapacity);
        public int ReadyLeaderboardCount => Mathf.Clamp(readyLeaderboardCount, 1, LeaderboardCapacity);
        public int DeveloperBestAltitude => Mathf.Max(developerBestAltitude, 0);
        public float BoothGoalKm => Mathf.Max(boothGoalKm, 0.1f);
        public int BoothGoalAltitude => Mathf.RoundToInt(BoothGoalKm * DailyLeaderboardRules.MetersPerKilometre);
        public float StaffResetHoldDuration => Mathf.Max(staffResetHoldDuration, 0.1f);
        public float StaffResetCornerSize => Mathf.Max(staffResetCornerSize, 1f);
        public float StaffResetConfirmationDuration => Mathf.Max(staffResetConfirmationDuration, 0f);
        public float InitialsButtonMinimumSize => Mathf.Max(initialsButtonMinimumSize, 120f);
        public float SpaceReachedMessageDuration => Mathf.Max(spaceReachedMessageDuration, 0f);
        public float FlightLineViewportY => Mathf.Clamp01(flightLineViewportY);
        public int FlightLinePenaltyPerTier => Mathf.Max(flightLinePenaltyPerTier, 0);
        public float FlightLineThickness => Mathf.Max(flightLineThickness, 0f);
        public Color FlightLineColor => flightLineColor;
        public float FlightLineFlashDuration => Mathf.Max(flightLineFlashDuration, 0f);
        public Color FlightLinePenaltyFlashColor => flightLinePenaltyFlashColor;
        public float SpawnIntervalStart => Mathf.Max(spawnInterval, MinimumSpawnInterval);
        public float SpawnIntervalEnd => Mathf.Max(spawnIntervalEnd, MinimumSpawnInterval);
        public float SpawnInterval => SpawnIntervalStart;
        public int PooledCloudCount => Mathf.Max(pooledCloudCount, 1);
        public int InitialCloudCount => Mathf.Max(initialCloudCount, 0);
        public float InitialCloudClearance => Mathf.Max(initialCloudClearance, 0f);
        public int SpawnPositionAttempts => Mathf.Max(spawnPositionAttempts, 1);
        public float SinkSpeedStart => Mathf.Max(sinkSpeed, 0f);
        public float SinkSpeedEnd => Mathf.Max(sinkSpeedEnd, 0f);
        public float SinkVelocityResponse => Mathf.Max(sinkVelocityResponse, 0f);
        public float MaxCloudSpeed => Mathf.Max(maxCloudSpeed, 0.01f);
        public float SinkSpeed => SinkSpeedStart;
        public float LinearDrag => Mathf.Max(linearDrag, 0f);
        public float CloudScreenEdgeBounce => Mathf.Clamp01(cloudScreenEdgeBounce);
        public float ChargedGlowScale => Mathf.Max(chargedGlowScale, 1f);
        public float ChargedGlowAlpha => Mathf.Clamp01(chargedGlowAlpha);
        public int ChargedGlowTextureSize => Mathf.Max(chargedGlowTextureSize, MinimumChargeGlowTextureSize);
        public int StratosphereAltitude => Mathf.Clamp(stratosphereAltitude, 0, int.MaxValue - 1);
        public int NearSpaceAltitude => Mathf.Max(nearSpaceAltitude, StratosphereAltitude + 1);
        public Gradient SkyGradient => skyGradient ??= CreateDefaultSkyGradient();
        public int StarFadeInAltitudeRange => Mathf.Max(starFadeInAltitudeRange, 1);
        public int StarCount => Mathf.Max(starCount, 0);
        public float StarSize => Mathf.Max(starSize, 0.001f);
        public float StarMaximumAlpha => Mathf.Clamp01(starMaximumAlpha);
        public float StarVerticalStep => Mathf.Clamp01(starVerticalStep);
        public int StarSortingOrder => starSortingOrder;
        public bool HasAllCloudTierSprites
        {
            get
            {
                if (tierSprites == null || tierSprites.Length < CloudTierCount)
                {
                    return false;
                }

                for (int index = 0; index < CloudTierCount; index++)
                {
                    if (tierSprites[index] == null)
                    {
                        return false;
                    }
                }

                return true;
            }
        }
        public float JetBelowFlightLineViewportOffset => Mathf.Clamp01(jetBelowFlightLineViewportOffset);
        public float JetScale => Mathf.Max(jetScale, 0.001f);
        public float JetBobAmplitude => Mathf.Max(jetBobAmplitude, 0f);
        public float JetBobFrequency => Mathf.Max(jetBobFrequency, 0f);
        public float JetContrailDuration => Mathf.Max(jetContrailDuration, 0.01f);
        public float JetContrailWidth => Mathf.Max(jetContrailWidth, 0f);
        public int JetSortingOrder => jetSortingOrder;
        public int JetContrailSortingOrder => jetContrailSortingOrder;
        public float WindRadius => Mathf.Max(windRadius, 0f);
        public float WindStrength => Mathf.Max(windStrength, 0f);
        public float MinimumWindStrength => Mathf.Min(Mathf.Max(minimumWindStrength, 0f), WindStrength);
        public float MaximumWindInputSpeed => Mathf.Max(maximumWindInputSpeed, 0.01f);
        public float MinimumWindInputSpeed => Mathf.Max(minimumWindInputSpeed, 0f);
        public float WindSmoothingTime => Mathf.Max(windSmoothingTime, 0f);
        public int WindIndicatorTextureSize => Mathf.Max(windIndicatorTextureSize, MinimumWindIndicatorTextureSize);
        public float WindIndicatorAlpha => Mathf.Clamp01(windIndicatorAlpha);
        public int WindIndicatorSortingOrder => windIndicatorSortingOrder;
        public int ScoreTextPoolSize => Mathf.Max(scoreTextPoolSize, 1);
        public float ScoreTextDuration => Mathf.Max(scoreTextDuration, 0f);
        public float ScoreTextRiseSpeed => Mathf.Max(scoreTextRiseSpeed, 0f);
        public float ScoreTextOffset => Mathf.Max(scoreTextOffset, 0f);
        public Color ScoreTextColor => scoreTextColor;
        public Color PenaltyTextColor => penaltyTextColor;
        public int StormThreshold => Mathf.Max(stormThreshold, MinimumStormThreshold);
        public float ChargeDuration => Mathf.Max(chargeDuration, 0f);
        public float StormRadius => Mathf.Max(stormRadius, 0f);
        public float StormForce => Mathf.Max(stormForce, 0f);
        public float PopScale => Mathf.Max(popScale, 1f);
        public float PopDuration => Mathf.Max(popDuration, 0f);
        public float FlashDuration => Mathf.Max(flashDuration, 0f);
        public int FeedbackParticlePoolSize => Mathf.Max(feedbackParticlePoolSize, 1);
        public Material FeedbackParticleMaterial => feedbackParticleMaterial;
        public int MergeParticleBaseCount => Mathf.Max(mergeParticleBaseCount, 0);
        public int MergeParticleCountPerTier => Mathf.Max(mergeParticleCountPerTier, 0);
        public float MergeParticleBaseSize => Mathf.Max(mergeParticleBaseSize, 0f);
        public float MergeParticleSizePerTier => Mathf.Max(mergeParticleSizePerTier, 0f);
        public float FeedbackParticleLifetime => Mathf.Max(feedbackParticleLifetime, 0.01f);
        public float FeedbackParticleSpeed => Mathf.Max(feedbackParticleSpeed, 0f);
        public int StormParticleBonusCount => Mathf.Max(stormParticleBonusCount, 0);
        public float StormParticleBonusSize => Mathf.Max(stormParticleBonusSize, 0f);
        public Color StormLightningColor => stormLightningColor;
        public Material LightningMaterial => lightningMaterial;
        public int LightningSegmentCount => Mathf.Max(lightningSegmentCount, 2);
        public float LightningJitter => Mathf.Max(lightningJitter, 0f);
        public float LightningDuration => Mathf.Max(lightningDuration, 0f);
        public float LightningFlickerInterval => Mathf.Max(lightningFlickerInterval, 0.001f);
        public float LightningWidth => Mathf.Max(lightningWidth, 0f);
        public int LightningSortingOrder => lightningSortingOrder;
        public float StormCameraTrauma => Mathf.Clamp01(stormCameraTrauma);
        public float PenaltyCameraTrauma => Mathf.Clamp01(penaltyCameraTrauma);
        public float CameraTraumaDecay => Mathf.Max(cameraTraumaDecay, 0f);
        public float CameraShakeMaximumOffset => Mathf.Max(cameraShakeMaximumOffset, 0f);
        public int PooledAudioSourceCount => Mathf.Max(pooledAudioSourceCount, 1);
        public float MasterVolume => Mathf.Clamp01(masterVolume);
        public AudioClip MergePopClip => mergePopClip;
        public AudioClip StormThunderClip => stormThunderClip;
        public AudioClip PenaltyClip => penaltyClip;
        public AudioClip StartChimeClip => startChimeClip;
        public AudioClip EndChimeClip => endChimeClip;
        public AudioClip WindLoopClip => windLoopClip;
        public float MergePitch => Mathf.Max(mergePitch, 0f);
        public float MergePitchPerTier => Mathf.Max(mergePitchPerTier, 0f);
        public float MergePitchVariation => Mathf.Max(mergePitchVariation, 0f);
        public float WindLoopMaximumVolume => Mathf.Clamp01(windLoopMaximumVolume);
        public float WindVolumeFadeSpeed => Mathf.Max(windVolumeFadeSpeed, 0f);
        public float NewRecordBounceDuration => Mathf.Max(newRecordBounceDuration, 0f);
        public float NewRecordBounceScale => Mathf.Max(newRecordBounceScale, 1f);
        public float ReadyPromptPulsePeriod => Mathf.Max(readyPromptPulsePeriod, 0.01f);
        public float ReadyPromptPulseScale => Mathf.Max(readyPromptPulseScale, 1f);
        public Sprite LightningTargetSprite => lightningTargetSprite;
        public AudioClip LightningTargetZapClip => lightningTargetZapClip;
        public int LightningTargetMinimumCount => Mathf.Max(lightningTargetMinimumCount, 1);
        public int LightningTargetMaximumCount => Mathf.Max(lightningTargetMaximumCount, LightningTargetMinimumCount);
        public float LightningTargetLifetime => Mathf.Max(lightningTargetLifetime, 0.01f);
        public int LightningTargetBonus => Mathf.Max(lightningTargetBonus, 0);
        public int PooledLightningTargetCount => Mathf.Max(pooledLightningTargetCount, 1);
        public int LightningTargetPlacementAttempts => Mathf.Max(lightningTargetPlacementAttempts, 1);
        public float LightningTargetMinimumViewportX => Mathf.Clamp01(lightningTargetMinimumViewportX);
        public float LightningTargetMaximumViewportX => Mathf.Clamp(lightningTargetMaximumViewportX, LightningTargetMinimumViewportX, 1f);
        public float LightningTargetMinimumViewportY => Mathf.Clamp01(lightningTargetMinimumViewportY);
        public float LightningTargetMaximumViewportY => Mathf.Clamp(lightningTargetMaximumViewportY, LightningTargetMinimumViewportY, 1f);
        public float LightningTargetCloudClearance => Mathf.Max(lightningTargetCloudClearance, 0f);
        public float LightningTargetMinimumSeparation => Mathf.Max(lightningTargetMinimumSeparation, 0f);
        public float LightningTargetTapRadius => Mathf.Max(lightningTargetTapRadius, 0.01f);
        public float LightningTargetRingRadius => Mathf.Max(lightningTargetRingRadius, 0.01f);
        public float LightningTargetRingThickness => Mathf.Clamp(lightningTargetRingThickness, 0.001f, 1f);
        public float LightningTargetFadeDuration => Mathf.Min(Mathf.Max(lightningTargetFadeDuration, 0f), LightningTargetLifetime);
        public float LightningTargetSpriteScale => Mathf.Max(lightningTargetSpriteScale, 0.01f);
        public int LightningTargetRingTextureSize => Mathf.Max(lightningTargetRingTextureSize, 8);
        public Color LightningTargetRingColor => lightningTargetRingColor;
        public float LightningTargetPromptFontSize => Mathf.Max(lightningTargetPromptFontSize, 0.01f);
        public float LightningTargetPromptVerticalOffset => Mathf.Max(lightningTargetPromptVerticalOffset, 0f);
        public float LightningTargetPromptBounceAmplitude => Mathf.Max(lightningTargetPromptBounceAmplitude, 0f);
        public float LightningTargetPromptBouncePeriod => Mathf.Max(lightningTargetPromptBouncePeriod, 0.01f);
        public float LightningTargetPromptOutlineWidth => Mathf.Clamp01(lightningTargetPromptOutlineWidth);
        public Color LightningTargetPromptColor => lightningTargetPromptColor;
        public Color LightningTargetPromptOutlineColor => lightningTargetPromptOutlineColor;
        public int LightningTargetPromptSortingOrder => lightningTargetPromptSortingOrder;
        public int LightningTargetSortingOrder => lightningTargetSortingOrder;
        public int LightningTargetRingSortingOrder => lightningTargetRingSortingOrder;
        public float DemoLightningTargetTapDelayMinimum => Mathf.Max(demoLightningTargetTapDelayMinimum, 0f);
        public float DemoLightningTargetTapDelayMaximum => Mathf.Max(demoLightningTargetTapDelayMaximum, DemoLightningTargetTapDelayMinimum);
        public float DemoLightningTargetTapChance => Mathf.Clamp01(demoLightningTargetTapChance);
        public int LightningTargetBurstParticleCount => Mathf.Max(lightningTargetBurstParticleCount, 0);
        public float LightningTargetBurstParticleSize => Mathf.Max(lightningTargetBurstParticleSize, 0f);

        public int GetMergeParticleCount(int tier)
        {
            int tierSteps = Mathf.Max(tier - FirstCloudTier, 0);
            return MergeParticleBaseCount + tierSteps * MergeParticleCountPerTier;
        }

        public float GetMergeParticleSize(int tier)
        {
            int tierSteps = Mathf.Max(tier - FirstCloudTier, 0);
            return MergeParticleBaseSize + tierSteps * MergeParticleSizePerTier;
        }

        public Color GetCloudColor(int colorId)
        {
            return colorId switch
            {
                1 => secondCloudColor,
                2 => thirdCloudColor,
                _ => firstCloudColor
            };
        }

        public Sprite GetCloudTierSprite(int tier)
        {
            if (tierSprites == null)
            {
                return null;
            }

            int tierIndex = tier - FirstCloudTier;
            return tierIndex >= 0 && tierIndex < CloudTierCount && tierIndex < tierSprites.Length
                ? tierSprites[tierIndex]
                : null;
        }

        public float GetCloudRadius(int tier)
        {
            if (cloudRadiiPerTier == null || cloudRadiiPerTier.Length == 0)
            {
                return MinimumCloudRadius;
            }

            int radiusIndex = Mathf.Clamp(tier - FirstCloudTier, 0, cloudRadiiPerTier.Length - 1);
            return Mathf.Max(cloudRadiiPerTier[radiusIndex], MinimumCloudRadius);
        }

        private static Gradient CreateDefaultSkyGradient()
        {
            Gradient gradient = new();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color32(102, 194, 255, 255), 0f),
                    new GradientColorKey(new Color32(255, 155, 94, 255), 0.5f),
                    new GradientColorKey(new Color32(7, 13, 36, 255), 1f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return gradient;
        }
    }
}