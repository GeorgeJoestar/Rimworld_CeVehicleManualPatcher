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
        internal TurretManager turretManager;
        internal TurretDefManager turretDefManager;

        internal List<IManager> allManagers = new List<IManager>();

        public ModSetting_VehicleCeArmorManualPatcher()
        {
            InitManagers();
        }

        private void InitManagers()
        {
            vehicleManager ??= new VehicleManager();
            turretManager ??= new TurretManager();
            turretDefManager ??= new TurretDefManager();

            allManagers = new List<IManager>
            {
                vehicleManager,
                turretManager,
                turretDefManager,
            };
        }

        public override void ExposeData()
        {
            base.ExposeData();

            Scribe_Deep.Look(ref vehicleManager, "vehicleManager");
            Scribe_Deep.Look(ref turretManager, "turretManager");
            Scribe_Deep.Look(ref turretDefManager, "turretDefManager");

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
