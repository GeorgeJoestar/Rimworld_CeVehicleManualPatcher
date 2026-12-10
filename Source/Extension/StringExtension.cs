using System;

namespace VehicleCeArmorManualPatcher.Extension
{
    public static class StringExtension
    {
        public static bool ContainsIgnoreCase(this string source, string target)
        {
            return source != null && target != null && source.IndexOf(target, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
