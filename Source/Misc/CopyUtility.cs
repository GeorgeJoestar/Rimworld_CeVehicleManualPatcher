using System.Collections.Generic;
using RimWorld;
using Verse;

namespace VehicleCeArmorManualPatcher.Misc
{
    internal static class CopyUtility
    {
        /// <summary>
        /// 深拷贝一组 StatModifier，避免多个 Def / Saveable 共享同一个实例。
        /// </summary>
        public static List<StatModifier> CopyStats(List<StatModifier> statModifiers)
        {
            if (statModifiers == null)
            {
                return null;
            }

            var copyStats = new List<StatModifier>(statModifiers.Count);
            foreach (StatModifier item in statModifiers)
            {
                var statModifier = new StatModifier();
                PropUtility.CopyPropValue(item, statModifier);
                copyStats.Add(statModifier);
            }

            return copyStats;
        }
    }
}
