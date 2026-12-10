using System;
using System.IO;
using System.Xml;
using VehicleCeArmorManualPatcher.Misc;
using Verse;

namespace VehicleCeArmorManualPatcher.Patch
{
    /// <summary>
    /// 单个 Def 的 patch 编辑单元。子类负责：
    /// 1. 用 Saveable 子对象接管该 Def 上需要编辑的数据；
    /// 2. 在 <see cref="MakePatch"/> 中把当前 Def 状态导出为 XML patch。
    /// </summary>
    public abstract class PatchBase<T> : IExposable where T : Def
    {
        private const string NullDefName = "null";

        protected string targetDefString = NullDefName;
        private T targetDefInt;

        public T targetDef
        {
            get
            {
                if (targetDefInt == null && targetDefString != NullDefName)
                {
                    targetDefInt = DefDatabase<T>.GetNamed(targetDefString, false);
                }
                return targetDefInt;
            }
            set
            {
                targetDefString = value?.defName ?? NullDefName;
                targetDefInt = value;
            }
        }

        public abstract string PatchName { get; }

        /// <summary>
        /// XML 里的 Def 节点名，默认按类型推导（ThingDef / Vehicles.VehicleDef / ...）。
        /// 特殊 mod 若使用不带命名空间的节点名，可在此覆写。
        /// </summary>
        protected virtual string DefTypeName => XmlUtility.NodeName<T>();

        public virtual void ExposeData()
        {
            Scribe_Values.Look(ref targetDefString, "def", NullDefName);
        }

        public abstract void Reset();

        public abstract void PostLoadInit();

        public virtual void ExportPatch(string dirPath)
        {
            if (targetDef == null)
            {
                MP_Log.Error($"Export skipped, target def of {typeof(T).Name} patch is null");
                return;
            }

            if (!ShouldExport())
            {
                return;
            }

            string folderPath = Path.Combine(dirPath, targetDef.modContentPack.PackageId, PatchName);
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            string filePath = Path.Combine(folderPath, targetDef.defName + ".xml");

            XmlElement root = null;
            XmlDocument xmlDoc = XmlUtility.CreateBasePatchDoc(ref root, targetDef.modContentPack.Name);

            MakePatch(xmlDoc, root);

            xmlDoc.Save(filePath);
        }

        protected abstract void MakePatch(XmlDocument xmlDoc, XmlElement root);

        /// <summary>
        /// 没有实际改动时不落盘，避免生成只有壳的空 patch。
        /// </summary>
        protected virtual bool ShouldExport() => true;
    }
}
