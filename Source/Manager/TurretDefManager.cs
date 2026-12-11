using UnityEngine;
using VehicleCeArmorManualPatcher.Patch;
using VehicleCeArmorManualPatcher.RenderRect;
using VehicleCeArmorManualPatcher.Misc;
using Vehicles;
using Verse;

namespace VehicleCeArmorManualPatcher.Manager
{
    /// <summary>
    /// 炮塔自身参数（射程 / 装填 / 预热 / 开火间隔）的管理器。
    /// 投射物的编辑在 <see cref="TurretManager"/> 里，两者共用「炮塔」这一页 UI。
    /// </summary>
    internal class TurretDefManager : MP_DefManagerBase<VehicleTurretDef>
    {
        internal static TurretDefManager instance;

        public TurretDefManager()
        {
            instance = this;
        }

        protected override void NewPatch(ref PatchBase<VehicleTurretDef> patch, VehicleTurretDef def)
        {
            patch = new TurretPatch(def);
        }

        public override void DoWindowContents(Rect rect)
        {
            // UI 由 TurretManager 统一绘制（炮塔列表 + 详情）
            TurretManager.instance?.DoWindowContents(rect);
        }
    }
}
