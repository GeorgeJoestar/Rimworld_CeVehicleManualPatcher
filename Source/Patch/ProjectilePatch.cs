using System.Xml;
using VehicleCeArmorManualPatcher.Misc;
using VehicleCeArmorManualPatcher.Saveable;
using Verse;

namespace VehicleCeArmorManualPatcher.Patch
{
    /// <summary>
    /// 弹丸 patch。
    /// 只改弹丸 def 自身的数值（原版弹丸改 armorPenetrationBase，CE 弹丸改
    /// armorPenetrationSharp/Blunt 等），不碰弹药 def、不碰炮塔指向 —— 因此对任何
    /// 「用 projectile 指定弹丸」的载具 mod 都通用。
    /// </summary>
    internal class ProjectilePatch : PatchBase<ThingDef>
    {
        private ProjectileFieldsSaveable fields;

        public override string PatchName => "Projectile";

        internal ProjectileFieldsSaveable FieldsData => fields;

        public ProjectilePatch() { }

        public ProjectilePatch(ThingDef def)
        {
            targetDef = def;
            if (def != null)
            {
                fields = new ProjectileFieldsSaveable(def);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref fields, "projectileFields");
        }

        public override void PostLoadInit()
        {
            if (targetDef == null)
            {
                return;
            }

            if (fields == null)
            {
                fields = new ProjectileFieldsSaveable(targetDef);
            }
            else
            {
                fields.PostLoadInit(targetDef);
            }
        }

        public override void Reset()
        {
            fields?.Reset();
        }

        protected override bool ShouldExport()
        {
            return targetDef?.projectile != null && fields != null && fields.HasChange;
        }

        protected override void MakePatch(XmlDocument xmlDoc, XmlElement root)
        {
            string defType = DefTypeName;
            string baseXPath = $"Defs/{defType}[defName=\"{targetDef.defName}\"]";

            // 有些 def 的 XML 里根本没有 <projectile> 节点（靠 ParentName 继承），先补一个空节点
            root.AppendChild(XmlUtility.AddIfNotExist(xmlDoc, defType, targetDef.defName, "projectile"));

            foreach (var pair in fields.ChangedValues())
            {
                root.AppendChild(XmlUtility.PatchReplaceValue(
                    xmlDoc,
                    $"{baseXPath}/projectile",
                    pair.Key,
                    pair.Value.ToString()));
            }
        }
    }
}
