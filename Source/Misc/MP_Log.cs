using System;
using Verse;

namespace VehicleCeArmorManualPatcher.Misc
{
    public static class MP_Log
    {
        private const string Prefix = "[CE Vehicle Patcher]";

        public static void Error(string message, Exception e = null, Def def = null)
        {
            string errorMessage = $"{Prefix} {message}";

            if (def != null)
                errorMessage += $" on Def {def.defName} From {def.modContentPack?.Name}";

            if (e != null)
                errorMessage += $" : {e}";

            if (def != null)
            {
                Log.ErrorOnce(errorMessage, def.GetHashCode());
            }
            else
            {
                Log.Error(errorMessage);
            }
        }

        public static void ErrorOnce(string message, int key, Exception e = null)
        {
            string errorMessage = $"{Prefix} {message}";

            if (e != null)
                errorMessage += $" : {e}";

            Log.ErrorOnce(errorMessage, key);
        }

        public static void Warning(string message)
        {
            Log.Warning($"{Prefix} {message}");
        }

        public static void Message(string message)
        {
            Log.Message($"{Prefix} {message}");
        }
    }
}
