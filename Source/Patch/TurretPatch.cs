using System.Globalization;
using System.Linq;
using System.Xml;
using VehicleCeArmorManualPatcher.Misc;
using VehicleCeArmorManualPatcher.Saveable;
using Vehicles;
using Verse;

namespace VehicleCeArmorManualPatcher.Patch
{
    /// <summary>
    /// 炮塔 patch：射程 / 最小射程 / 装填时间 / 预热时间（标量）
    /// 以及开火模式的「每次开火间隔」（整表重写 fireModes，避免继承与索引问题）。
    /// </summary>
    internal class TurretPatch : PatchBase<VehicleTurretDef>
    {
        private TurretScalarSaveable scalars;
        private TurretFireModeSaveable fireModes;

        public override string PatchName => "Turret";

        internal TurretScalarSaveable Scalars => scalars;
        internal TurretFireModeSaveable FireModes => fireModes;

        public TurretPatch() { }

        public TurretPatch(VehicleTurretDef def)
        {
            targetDef = def;
            if (def != null)
            {
                scalars = new TurretScalarSaveable(def);
                fireModes = new TurretFireModeSaveable(def);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref scalars, "turretScalars");
            Scribe_Deep.Look(ref fireModes, "turretFireModes");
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
        }

        public override void Reset()
        {
            scalars?.Reset();
            fireModes?.Reset();
        }

        protected override bool ShouldExport()
        {
            return targetDef != null
                   && ((scalars != null && scalars.HasChange) || (fireModes != null && fireModes.HasChange));
        }

        protected override void MakePatch(XmlDocument xmlDoc, XmlElement root)
        {
            string defType = DefTypeName;
            string baseXPath = $"Defs/{defType}[defName=\"{targetDef.defName}\"]";

            if (scalars != null && scalars.HasChange)
            {
                foreach (var pair in scalars.ChangedValues())
                {
                    root.AppendChild(XmlUtility.PatchReplaceValue(
                        xmlDoc,
                        baseXPath,
                        pair.Key,
                        pair.Value.ToString(CultureInfo.InvariantCulture)));
                }
            }

            if (fireModes != null && fireModes.HasChange)
            {
                AppendFireModes(xmlDoc, root, baseXPath);
            }
        }

        /// <summary>
        /// 整表重写 fireModes：原 def 可能靠 ParentName 继承、或用了 spreadRadius 这类别名，
        /// 逐字段 conditional 会有命中不到的风险，所以这里直接序列化当前 live 列表。
        /// </summary>
        private void AppendFireModes(XmlDocument xmlDoc, XmlElement root, string baseXPath)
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

            XmlElement matchElement = XmlUtility.PatchReplace(xmlDoc, $"{baseXPath}/fireModes", valueElement, "match");
            XmlElement noMatchElement = XmlUtility.PatchAdd(xmlDoc, baseXPath, valueElement, "nomatch");

            root.AppendChild(XmlUtility.PatchConditional(xmlDoc, $"{baseXPath}/fireModes", matchElement, noMatchElement));
        }
    }
}
