using System;

namespace RaceTech.Services
{
    public static class CalibrationStandards
    {
        public const string Iso = "ISO";
        public const string Usa = "USA";

        public static string Normalize(string value)
        {
            return string.Equals(value, Usa, StringComparison.OrdinalIgnoreCase) ? Usa : Iso;
        }

        public static bool IsUsa(string value) => Normalize(value) == Usa;

        public static string Label(string value)
        {
            return IsUsa(value)
                ? "USA Standard — As Found / As Left"
                : "ISO/IEC 17025 — Uncertainty";
        }
    }
}
