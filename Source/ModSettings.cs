using System.Collections.Generic;
using VehicleCeArmorManualPatcher.Manager;
using VehicleCeArmorManualPatcher.Misc;
using RimWorld;
using Verse;

namespace VehicleCeArmorManualPatcher
{
    public class ModSetting_VehicleCeArmorManualPatcher : ModSettings
    {
        internal VehicleManager vehicleManager;

        internal List<IManager> allManagers = new List<IManager>();

        public ModSetting_VehicleCeArmorManualPatcher()
        {
            InitManagers();
        }

        private void InitManagers()
        {
            vehicleManager ??= new VehicleManager();

            allManagers = new List<IManager>
            {
                vehicleManager,
            };
        }

        public override void ExposeData()
        {
            base.ExposeData();

            Scribe_Deep.Look(ref vehicleManager, "vehicleManager");

            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                InitManagers();
            }
        }

        public void PostLoad()
        {
            foreach (IManager manager in allManagers)
            {
                manager?.PostLoadInit();
            }
        }

        public void ExportPatch()
        {
            XmlUtility.CreateBasicFolders();

            foreach (IManager manager in allManagers)
            {
                manager?.ExportAll();
            }

            Messages.Message("MP_ExportDone".Translate(XmlUtility.RootPath), MessageTypeDefOf.NeutralEvent);
        }
    }
}
