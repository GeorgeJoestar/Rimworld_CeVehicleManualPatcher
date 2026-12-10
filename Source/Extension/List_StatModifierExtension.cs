using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace VehicleCeArmorManualPatcher.Extension
{
    internal static class List_StatModifierExtension
    {
        public static void SetStatValue(this List<StatModifier> list, StatDef stat, float value)
        {
            if (list == null || stat == null)
            {
                return;
            }

            StatModifier existing = list.FirstOrDefault(m => m.stat == stat);
            if (existing != null)
            {
                existing.value = value;
            }
            else
            {
                list.Add(new StatModifier { stat = stat, value = value });
            }
        }

        public static void RemoveStat(this List<StatModifier> list, StatDef stat)
        {
            if (list == null || stat == null)
            {
                return;
            }
            list.RemoveAll(m => m.stat == stat);
        }
    }
}
