using System.Collections.Generic;
using CombatExtended;
using RimWorld;
using Verse;

namespace VehicleCeArmorManualPatcher.Misc
{
    /// <summary>
    /// 载具护甲相关的 StatDef 集合。
    /// 延迟初始化：这些 DefOf 字段必须在 DefDatabase 加载完成后才能访问。
    /// </summary>
    public static class CEVehicleStats
    {
        private static List<StatDef> armorStats;

        public static List<StatDef> ArmorStats
        {
            get
            {
                if (armorStats == null)
                {
                    armorStats = new List<StatDef>
                    {
                        StatDefOf.ArmorRating_Sharp,
                        StatDefOf.ArmorRating_Blunt,
                        StatDefOf.ArmorRating_Heat,
                        CE_StatDefOf.ArmorRating_Electric,
                    };
                }
                return armorStats;
            }
        }

        public static float? FindValue(List<StatModifier> modifiers, StatDef stat)
        {
            if (modifiers == null || stat == null)
            {
                return null;
            }

            foreach (StatModifier modifier in modifiers)
            {
                if (modifier?.stat == stat)
                {
                    return modifier.value;
                }
            }
            return null;
        }
    }
}
