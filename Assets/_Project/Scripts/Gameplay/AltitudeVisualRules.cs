using System;

namespace Cloudburst.Gameplay
{
    public enum AltitudeZone
    {
        Troposphere,
        Stratosphere,
        NearSpace
    }

    public static class AltitudeVisualRules
    {
        public static AltitudeZone GetZone(int altitude, int stratosphereAltitude, int nearSpaceAltitude)
        {
            int safeAltitude = Math.Max(altitude, 0);
            int safeStratosphereAltitude = Math.Min(Math.Max(stratosphereAltitude, 0), int.MaxValue - 1);
            int safeNearSpaceAltitude = Math.Max(nearSpaceAltitude, safeStratosphereAltitude + 1);

            if (safeAltitude >= safeNearSpaceAltitude)
            {
                return AltitudeZone.NearSpace;
            }

            return safeAltitude >= safeStratosphereAltitude
                ? AltitudeZone.Stratosphere
                : AltitudeZone.Troposphere;
        }

        public static string GetZoneLabel(AltitudeZone zone)
        {
            return zone switch
            {
                AltitudeZone.Stratosphere => "STRATOSPHERE",
                AltitudeZone.NearSpace => "NEAR SPACE",
                _ => "TROPOSPHERE"
            };
        }

        public static float GetSkyProgress(int altitude, int nearSpaceAltitude)
        {
            int safeAltitude = Math.Max(altitude, 0);
            int safeNearSpaceAltitude = Math.Max(nearSpaceAltitude, 1);
            return Clamp01(safeAltitude / (float)safeNearSpaceAltitude);
        }

        public static float GetStarFadeProgress(int altitude, int nearSpaceAltitude, int fadeInAltitudeRange)
        {
            int safeAltitude = Math.Max(altitude, 0);
            int safeNearSpaceAltitude = Math.Max(nearSpaceAltitude, 0);
            int safeFadeInAltitudeRange = Math.Max(fadeInAltitudeRange, 1);
            int altitudeIntoNearSpace = Math.Max(safeAltitude - safeNearSpaceAltitude, 0);
            return Clamp01(altitudeIntoNearSpace / (float)safeFadeInAltitudeRange);
        }

        private static float Clamp01(float value)
        {
            return Math.Max(0f, Math.Min(value, 1f));
        }
    }
}