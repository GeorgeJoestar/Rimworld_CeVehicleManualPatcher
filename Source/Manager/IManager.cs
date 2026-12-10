using UnityEngine;
using Verse;

namespace VehicleCeArmorManualPatcher.Manager
{
    public interface IManager : IExposable
    {
        void PostLoadInit();
        void ExportAll();
        void DoWindowContents(Rect rect);
    }
}
