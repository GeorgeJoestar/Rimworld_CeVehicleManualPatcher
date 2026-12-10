using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VehicleCeArmorManualPatcher.Misc;
using VehicleCeArmorManualPatcher.Patch;
using VehicleCeArmorManualPatcher.RenderRect;
using Vehicles;
using Verse;

namespace VehicleCeArmorManualPatcher.Manager
{
    internal class VehicleManager : MP_DefManagerBase<VehicleDef>
    {
        internal static VehicleManager instance;
        internal static VehicleDef curVehicleDef;

        private readonly Rect_VehicleList vehicleList = new Rect_VehicleList();
        private readonly Rect_VehicleInfo vehicleInfo = new Rect_VehicleInfo();

        public VehicleManager()
        {
            instance = this;
        }

        public static IEnumerable<VehicleDef> AllVehicles =>
            DefDatabase<VehicleDef>.AllDefsListForReading
                .Where(v => v != null && !string.IsNullOrEmpty(v.defName) && v.defName != null)
                .OrderBy(v => v.label ?? v.defName);

        protected override void NewPatch(ref PatchBase<VehicleDef> patch, VehicleDef def)
        {
            patch = new VehiclePatch(def);
        }

        public override void DoWindowContents(Rect rect)
        {
            Rect leftRect = rect.LeftPart(0.3f);
            Rect rightRect = rect.RightPart(0.7f);
            leftRect.width -= 20f;

            try
            {
                vehicleList.DoWindowContents(leftRect);
            }
            catch (System.Exception e)
            {
                MP_Log.Error("Vehicle list error", e);
            }

            try
            {
                vehicleInfo.DoWindowContents(rightRect);
            }
            catch (System.Exception e)
            {
                MP_Log.Error("Vehicle info error", e, curVehicleDef);
            }
        }
    }
}
