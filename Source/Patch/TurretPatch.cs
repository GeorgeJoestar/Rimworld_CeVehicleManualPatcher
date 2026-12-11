using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml;
using UnityEngine;
using VehicleCeArmorManualPatcher.Misc;
using VehicleCeArmorManualPatcher.Saveable;
using Vehicles;
using Verse;
using FireMode = Vehicles.FireMode;

namespace VehicleCeArmorManualPatcher.Patch
{
    /// <summary>
    /// 炮塔 patch：
    /// 1) 标量（射程 / 装填 / 预热 / 弹匣 / 转速 / 自动索敌）
    /// 2) 开火模式的逐子字段（每次开火间隔、每轮发数、轮间隔、精度…）
    /// 3) 过热（cooldown）三字段
    /// 全部走 Conditional 逐字段导出；只有整节点缺失时才一次性写全量。
    /// </summary>
    internal class TurretPatch : PatchBase<VehicleTurretDef>
    {
        private TurretScalarSaveable scalars;
        private TurretFireModeSaveable fireModes;
        private TurretCooldownSaveable cooldown;

        public override string PatchName => "Turret";

        internal TurretScalarSaveable Scalars => scalars;
        internal TurretFireModeSaveable FireModes => fireModes;
        internal TurretCooldownSaveable Cooldown => cooldown;

        public TurretPatch() { }

        public TurretPatch(VehicleTurretDef def)
        {
            targetDef = def;
            if (def != null)
            {
                scalars = new TurretScalarSaveable(def);
                fireModes = new TurretFireModeSaveable(def);
                cooldown = new TurretCooldownSaveable(def);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref scalars, "turretScalars");
            Scribe_Deep.Look(ref fireModes, "turretFireModes");
            Scribe_Deep.Look(ref cooldown, "turretCooldown");
        }

        public override void PostLoadInit()
        {
            if (targetDef == null)
            {
                return;
            }

            if (scalars == null)
            {
                scalars = new TurretScalarSaveable(targetDef);
            }
            else
            {
                scalars.PostLoadInit(targetDef);
            }

            if (fireModes == null)
            {
                fireModes = new TurretFireModeSaveable(targetDef);
            }
            else
            {
                fireModes.PostLoadInit(targetDef);
            }

            if (cooldown == null)
            {
                cooldown = new TurretCooldownSaveable(targetDef);
            }
            else
            {
                cooldown.PostLoadInit(targetDef);
            }
        }

        public override void Reset()
        {
            scalars?.Reset();
            fireModes?.Reset();
            cooldown?.Reset();
        }

        protected override bool ShouldExport()
        {
            return targetDef != null
                   && ((scalars != null && scalars.HasChange)
                       || (fireModes != null && fireModes.HasChange)
                       || (cooldown != null && cooldown.HasChange));
        }

        protected override void MakePatch(XmlDocument xmlDoc, XmlElement root)
        {
            string defType = DefTypeName;
            string baseXPath = $"Defs/{defType}[defName=\"{targetDef.defName}\"]";

            if (scalars != null && scalars.HasChange)
            {
                foreach (KeyValuePair<string, float> pair in scalars.ChangedValues())
                {
                    root.AppendChild(XmlUtility.PatchReplaceValue(
                        xmlDoc,
                        baseXPath,
                        pair.Key,
                        FormatScalar(pair.Key, pair.Value)));
                }
            }

            if (fireModes != null && fireModes.HasChange)
            {
                AppendFireModes(xmlDoc, root, baseXPath);
            }

            if (cooldown != null && cooldown.HasChange)
            {
                AppendCooldown(xmlDoc, root, baseXPath);
            }
        }

        // ------------------------------------------------------------ fireModes

        /// <summary>
        /// 逐字段导出。先给整个 fireModes 节点做一次兜底（缺失时写全量，且用 live 值），
        /// 之后的逐字段 Conditional 在两种情况下都能命中，不会产生 patch 失败日志。
        /// </summary>
        private void AppendFireModes(XmlDocument xmlDoc, XmlElement root, string baseXPath)
        {
            root.AppendChild(XmlUtility.PatchConditional(
                xmlDoc,
                $"{baseXPath}/fireModes",
                null,
                XmlUtility.PatchAdd(xmlDoc, baseXPath, SerializeFireModes(xmlDoc), "nomatch")));

            foreach (int index in fireModes.ChangedIndexes().OrderBy(x => x))
            {
                if (targetDef.fireModes == null || index < 0 || index >= targetDef.fireModes.Count)
                {
                    continue;
                }

                FireMode mode = targetDef.fireModes[index];
                if (mode == null)
                {
                    continue;
                }

                string liXPath = $"{baseXPath}/fireModes/li[{index + 1}]";

                // IntRange 的 .min/.max 合并成一次写入
                HashSet<string> rangeNames = new HashSet<string>();
                foreach (var change in fireModes.ChangedValues().Where(x => x.Index == index))
                {
                    string fieldKey = change.FieldKey;
                    string nodeName = FireModeFields.XmlName(fieldKey);
                    if (FireModeFields.StripRangeSuffix(fieldKey) != fieldKey)
                    {
                        if (!rangeNames.Add(nodeName))
                        {
                            continue;
                        }
                    }

                    root.AppendChild(XmlUtility.PatchReplaceValue(
                        xmlDoc,
                        liXPath,
                        nodeName,
                        FireModeFields.XmlValue(fieldKey, mode)));
                }
            }
        }

        private XmlElement SerializeFireModes(XmlDocument xmlDoc)
        {
            XmlElement valueElement = xmlDoc.CreateElement("fireModes");

            foreach (FireMode mode in targetDef.fireModes ?? Enumerable.Empty<FireMode>())
            {
                if (mode == null)
                {
                    continue;
                }

                XmlElement li = xmlDoc.CreateElement("li");

                if (!mode.label.NullOrEmpty())
                {
                    XmlUtility.AddChildElement(xmlDoc, li, "label", mode.label);
                }
                if (!mode.texPath.NullOrEmpty())
                {
                    XmlUtility.AddChildElement(xmlDoc, li, "texPath", mode.texPath);
                }

                XmlUtility.AddChildElement(xmlDoc, li, "shotsPerBurst", mode.shotsPerBurst.ToString());
                XmlUtility.AddChildElement(xmlDoc, li, "ticksBetweenShots", mode.ticksBetweenShots.ToString());
                XmlUtility.AddChildElement(xmlDoc, li, "ticksBetweenBursts", mode.ticksBetweenBursts.ToString());
                XmlUtility.AddChildElement(xmlDoc, li, "burstsTillWarmup", mode.burstsTillWarmup.ToString());
                XmlUtility.AddChildElement(xmlDoc, li, "canMiss", mode.canMiss ? "true" : "false");
                XmlUtility.AddChildElement(xmlDoc, li, "applyShooterAccuracy", mode.applyShooterAccuracy ? "true" : "false");
                XmlUtility.AddChildElement(xmlDoc, li, "forcedMissRadius", mode.forcedMissRadius.ToString(CultureInfo.InvariantCulture));
                XmlUtility.AddChildElement(xmlDoc, li, "accuracyTouch", mode.accuracyTouch.ToString(CultureInfo.InvariantCulture));
                XmlUtility.AddChildElement(xmlDoc, li, "accuracyShort", mode.accuracyShort.ToString(CultureInfo.InvariantCulture));
                XmlUtility.AddChildElement(xmlDoc, li, "accuracyMedium", mode.accuracyMedium.ToString(CultureInfo.InvariantCulture));
                XmlUtility.AddChildElement(xmlDoc, li, "accuracyLong", mode.accuracyLong.ToString(CultureInfo.InvariantCulture));

                valueElement.AppendChild(li);
            }

            return valueElement;
        }

        // ------------------------------------------------------------ cooldown

        private void AppendCooldown(XmlDocument xmlDoc, XmlElement root, string baseXPath)
        {
            XmlElement valueElement = xmlDoc.CreateElement("cooldown");
            foreach (TurretField field in CooldownFields.All)
            {
                XmlUtility.AddChildElement(
                    xmlDoc,
                    valueElement,
                    field.Name,
                    field.Get(targetDef.cooldown).ToString("0.####", CultureInfo.InvariantCulture));
            }

            root.AppendChild(XmlUtility.PatchConditional(
                xmlDoc,
                $"{baseXPath}/cooldown",
                null,
                XmlUtility.PatchAdd(xmlDoc, baseXPath, valueElement, "nomatch")));

            foreach (KeyValuePair<string, float> pair in cooldown.ChangedValues())
            {
                root.AppendChild(XmlUtility.PatchReplaceValue(
                    xmlDoc,
                    $"{baseXPath}/cooldown",
                    pair.Key,
                    pair.Value.ToString("0.####", CultureInfo.InvariantCulture)));
            }
        }

        // ------------------------------------------------------------ 格式化

        private static string FormatScalar(string fieldName, float value)
        {
            TurretField field = TurretFields.Find(fieldName);
            if (field == null)
            {
                return value.ToString("0.####", CultureInfo.InvariantCulture);
            }

            return field.Kind switch
            {
                TurretValueKind.Bool => value >= 0.5f ? "true" : "false",
                TurretValueKind.Int => Mathf.RoundToInt(value).ToString(CultureInfo.InvariantCulture),
                _ => value.ToString("0.####", CultureInfo.InvariantCulture),
            };
        }
    }
}
