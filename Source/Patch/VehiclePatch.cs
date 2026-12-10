using System.Collections.Generic;
using System.Linq;
using System.Xml;
using RimWorld;
using VehicleCeArmorManualPatcher.Misc;
using VehicleCeArmorManualPatcher.Saveable;
using Vehicles;
using Verse;

namespace VehicleCeArmorManualPatcher.Patch
{
    /// <summary>
    /// 载具 patch：
    /// - 整车 statBases（只导出与原始值有差异的护甲相关 stat）
    /// - 部件级 armor（仅已有 components[].key；无 armor 块时用 Add，有则逐条 Replace/Remove）
    /// - 部件 health（Vehicle Framework 的结构值，CE 会用它做 bulk 判定）
    /// </summary>
    internal class VehiclePatch : PatchBase<VehicleDef>
    {
        private const float Epsilon = 0.0001f;

        private StatListSaveable<VehicleDef> statBases;

        // Scribe label 保持 "componentArmor" 以兼容旧版 ModSettings
        private VehicleComponentSaveable components;

        public override string PatchName => "Vehicle";

        internal VehicleComponentSaveable ComponentsData => components;

        public VehiclePatch() { }

        public VehiclePatch(VehicleDef def)
        {
            targetDef = def;
            if (def == null)
            {
                return;
            }

            statBases = new StatListSaveable<VehicleDef>(def, d => d.statBases, (d, list) => d.statBases = list);
            components = new VehicleComponentSaveable(def);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref statBases, "statBases");
            Scribe_Deep.Look(ref components, "componentArmor");
        }

        public override void PostLoadInit()
        {
            if (targetDef == null)
            {
                return;
            }

            if (statBases == null)
            {
                statBases = new StatListSaveable<VehicleDef>(targetDef, d => d.statBases, (d, list) => d.statBases = list);
            }
            else
            {
                statBases.Attach(targetDef, d => d.statBases, (d, list) => d.statBases = list);
            }

            if (components == null)
            {
                components = new VehicleComponentSaveable(targetDef);
            }
            else
            {
                components.PostLoadInit(targetDef);
            }
        }

        public override void Reset()
        {
            statBases?.Reset();
            components?.Reset();
        }

        protected override bool ShouldExport()
        {
            if (targetDef == null)
            {
                return false;
            }

            if (statBases != null && CEVehicleStats.ArmorStats.Any(stat =>
                    !Same(CEVehicleStats.FindValue(targetDef.statBases, stat),
                          CEVehicleStats.FindValue(statBases.OriginalStats, stat))))
            {
                return true;
            }

            if (components != null)
            {
                foreach (string componentKey in components.ManagedComponents)
                {
                    if (HealthDiffers(componentKey))
                    {
                        return true;
                    }

                    if (!components.OriginalHasArmorBlock(componentKey))
                    {
                        if (CEVehicleStats.ArmorStats.Any(stat => components.GetValue(componentKey, stat).HasValue))
                        {
                            return true;
                        }
                        continue;
                    }

                    if (CEVehicleStats.ArmorStats.Any(stat =>
                            !Same(components.GetValue(componentKey, stat),
                                  components.GetOriginalValue(componentKey, stat))))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool HealthDiffers(string componentKey)
        {
            VehicleComponentProperties props = FindComponent(componentKey);
            int? original = components.GetOriginalHealth(componentKey);
            return props != null && original.HasValue && props.health != original.Value;
        }

        private VehicleComponentProperties FindComponent(string componentKey)
        {
            return targetDef?.components?.FirstOrDefault(p => p != null && p.key == componentKey);
        }

        protected override void MakePatch(XmlDocument xmlDoc, XmlElement root)
        {
            if (targetDef == null)
            {
                return;
            }

            string defType = DefTypeName;
            string baseXPath = $"Defs/{defType}[defName=\"{targetDef.defName}\"]";

            AppendStatBasePatch(xmlDoc, root, defType, baseXPath);
            AppendComponentPatch(xmlDoc, root, baseXPath);
        }

        private void AppendStatBasePatch(XmlDocument xmlDoc, XmlElement root, string defType, string baseXPath)
        {
            if (statBases == null)
            {
                return;
            }

            bool ensuredStatBasesNode = false;

            foreach (StatDef stat in CEVehicleStats.ArmorStats)
            {
                float? current = CEVehicleStats.FindValue(targetDef.statBases, stat);
                float? original = CEVehicleStats.FindValue(statBases.OriginalStats, stat);

                if (Same(current, original))
                {
                    continue;
                }

                if (!ensuredStatBasesNode)
                {
                    root.AppendChild(XmlUtility.AddIfNotExist(xmlDoc, defType, targetDef.defName, "statBases"));
                    ensuredStatBasesNode = true;
                }

                AppendStatEntry(xmlDoc, root, $"{baseXPath}/statBases", stat, current);
            }
        }

        private void AppendComponentPatch(XmlDocument xmlDoc, XmlElement root, string baseXPath)
        {
            if (components == null || targetDef.components == null)
            {
                return;
            }

            foreach (string componentKey in components.ManagedComponents.ToList())
            {
                if (FindComponent(componentKey) == null)
                {
                    MP_Log.Warning($"Component '{componentKey}' no longer exists on {targetDef.defName}, skipped at export");
                    continue;
                }

                string componentXPath = $"{baseXPath}/components/li[key=\"{componentKey}\"]";

                AppendComponentHealth(xmlDoc, root, componentKey, componentXPath);

                if (!components.OriginalHasArmorBlock(componentKey))
                {
                    AppendNewArmorBlock(xmlDoc, root, componentKey, componentXPath);
                }
                else
                {
                    AppendArmorEntryDiff(xmlDoc, root, componentKey, componentXPath);
                }
            }
        }

        private void AppendComponentHealth(XmlDocument xmlDoc, XmlElement root, string componentKey, string componentXPath)
        {
            if (!HealthDiffers(componentKey))
            {
                return;
            }

            VehicleComponentProperties props = FindComponent(componentKey);
            root.AppendChild(XmlUtility.PatchReplaceValue(xmlDoc, componentXPath, "health", props.health.ToString()));
        }

        /// <summary>原 def 没有 armor 块：一次性 Add 整个 armor。</summary>
        private void AppendNewArmorBlock(XmlDocument xmlDoc, XmlElement root, string componentKey, string componentXPath)
        {
            List<StatDef> statsWithValue = CEVehicleStats.ArmorStats
                .Where(stat => components.GetValue(componentKey, stat).HasValue)
                .ToList();

            if (statsWithValue.Count == 0)
            {
                return;
            }

            XmlElement armorElement = xmlDoc.CreateElement("armor");
            foreach (StatDef stat in statsWithValue)
            {
                XmlUtility.AddChildElement(xmlDoc, armorElement, stat.defName, components.GetValue(componentKey, stat).Value.ToString());
            }

            root.AppendChild(XmlUtility.PatchAdd(xmlDoc, componentXPath, armorElement));
        }

        /// <summary>原 def 已有 armor 块：按条目输出 Replace/Add/Remove。</summary>
        private void AppendArmorEntryDiff(XmlDocument xmlDoc, XmlElement root, string componentKey, string componentXPath)
        {
            string armorXPath = $"{componentXPath}/armor";

            foreach (StatDef stat in CEVehicleStats.ArmorStats)
            {
                float? current = components.GetValue(componentKey, stat);
                float? original = components.GetOriginalValue(componentKey, stat);

                if (Same(current, original))
                {
                    continue;
                }

                AppendStatEntry(xmlDoc, root, armorXPath, stat, current);
            }
        }

        private static void AppendStatEntry(XmlDocument xmlDoc, XmlElement root, string listXPath, StatDef stat, float? value)
        {
            if (value.HasValue)
            {
                root.AppendChild(XmlUtility.PatchReplaceValue(xmlDoc, listXPath, stat.defName, value.Value.ToString()));
            }
            else
            {
                root.AppendChild(XmlUtility.PatchRemove(xmlDoc, $"{listXPath}/{stat.defName}"));
            }
        }

        private static bool Same(float? a, float? b)
        {
            if (a.HasValue != b.HasValue)
            {
                return false;
            }
            if (!a.HasValue)
            {
                return true;
            }
            return System.Math.Abs(a.Value - b.Value) < Epsilon;
        }
    }
}
