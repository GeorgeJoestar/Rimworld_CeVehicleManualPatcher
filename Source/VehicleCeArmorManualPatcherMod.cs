using UnityEngine;
using VehicleCeArmorManualPatcher.Manager;
using VehicleCeArmorManualPatcher.Misc;
using Verse;

namespace VehicleCeArmorManualPatcher
{
    public class VehicleCeArmorManualPatcherMod : Mod
    {
        public static ModSetting_VehicleCeArmorManualPatcher settings { get; private set; }

        private static int curTab = 0;

        public VehicleCeArmorManualPatcherMod(ModContentPack content) : base(content)
        {
            settings = GetSettings<ModSetting_VehicleCeArmorManualPatcher>();
        }

        public override string SettingsCategory() => "CE Vehicle Manual Patcher";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            const float TabWidth = 150f;
            const float TabHeight = 28f;

            Rect tabBarRect = new Rect(inRect.x, inRect.y + 4f, inRect.width, TabHeight);
            Rect vehicleTabRect = new Rect(tabBarRect.x, tabBarRect.y, TabWidth, TabHeight);
            Rect turretTabRect = new Rect(vehicleTabRect.xMax + 6f, tabBarRect.y, TabWidth, TabHeight);

            DrawTab(vehicleTabRect, "MP_TabVehicle".Translate(), 0);
            DrawTab(turretTabRect, "MP_TabTurret".Translate(), 1);

            inRect.y += TabHeight + 10f;
            inRect.height -= TabHeight + 10f;

            if (curTab == 0)
            {
                VehicleManager.instance?.DoWindowContents(inRect);
            }
            else
            {
                TurretManager.instance?.DoWindowContents(inRect);
            }

            WidgetsUtility.UtilityTick();
        }

        private static void DrawTab(Rect rect, TaggedString label, int index)
        {
            bool selected = curTab == index;

            if (selected)
            {
                Widgets.DrawHighlightSelected(rect);
            }

            if (Widgets.ButtonText(rect, label))
            {
                curTab = index;
                WidgetsUtility.ResetTextFieldBuffer();
            }

            Widgets.DrawHighlightIfMouseover(rect);
        }
    }
}
