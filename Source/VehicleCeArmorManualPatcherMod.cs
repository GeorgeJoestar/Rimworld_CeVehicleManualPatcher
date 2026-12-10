using UnityEngine;
using VehicleCeArmorManualPatcher.Manager;
using VehicleCeArmorManualPatcher.Misc;
using Verse;

namespace VehicleCeArmorManualPatcher
{
    public class VehicleCeArmorManualPatcherMod : Mod
    {
        public static ModSetting_VehicleCeArmorManualPatcher settings { get; private set; }

        public VehicleCeArmorManualPatcherMod(ModContentPack content) : base(content)
        {
            settings = GetSettings<ModSetting_VehicleCeArmorManualPatcher>();
        }

        public override string SettingsCategory() => "CE Vehicle Armor Manual Patcher";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            inRect.y += 10f;
            inRect.height -= 10f;

            VehicleManager.instance?.DoWindowContents(inRect);

            WidgetsUtility.UtilityTick();
        }
    }
}
