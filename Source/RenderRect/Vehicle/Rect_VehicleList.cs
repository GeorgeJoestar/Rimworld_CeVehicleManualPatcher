using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using RimWorld;
using VehicleCeArmorManualPatcher.Extension;
using VehicleCeArmorManualPatcher.Manager;
using VehicleCeArmorManualPatcher.Misc;
using Vehicles;
using Verse;

namespace VehicleCeArmorManualPatcher.RenderRect
{
    internal class Rect_VehicleList : RenderRectBase
    {
        private Vector2 scrollPosition = Vector2.zero;
        private float viewHeight = 0f;

        private string keyWords;
        private ModContentPack curMod;
        private bool modifiedOnly;

        private List<ModContentPack> activeMods;

        private List<ModContentPack> ActiveMods
        {
            get
            {
                if (activeMods == null)
                {
                    activeMods = DefDatabase<VehicleDef>.AllDefsListForReading
                        .Select(x => x.modContentPack)
                        .Where(x => x != null)
                        .Distinct()
                        .ToList();
                }
                return activeMods;
            }
        }

        private VehicleManager manager => VehicleManager.instance;

        private IEnumerable<VehicleDef> FilteredDefs
        {
            get
            {
                IEnumerable<VehicleDef> list = VehicleManager.AllVehicles;

                if (!keyWords.NullOrEmpty())
                {
                    list = list.Where(x => (x.label ?? x.defName).ContainsIgnoreCase(keyWords) || x.defName.ContainsIgnoreCase(keyWords));
                }

                if (curMod != null)
                {
                    list = list.Where(x => x.modContentPack == curMod);
                }

                if (modifiedOnly)
                {
                    list = list.Where(manager.HasPatch);
                }

                return list;
            }
        }

        public override void DoWindowContents(Rect rect)
        {
            var listing = new Listing_Standard();
            listing.Begin(rect);

            listing.ButtonTextLine("MP_Source".Translate(), curMod?.Name ?? "MP_All".Translate(), delegate
            {
                var options = new List<ModContentPack> { null };
                options.AddRange(ActiveMods);

                FloatMenuUtility.MakeMenu(options,
                    mod => mod?.Name ?? "MP_All".Translate(),
                    mod => delegate { curMod = mod; });
            }, fieldWidth: 150f);

            listing.FieldLine("MP_ModifiedOnly".Translate(), ref modifiedOnly);

            listing.SearchBar(ref keyWords);

            WidgetsUtility.ScrollView(
                listing.GetRect(Mathf.Max(0f, rect.height - listing.CurHeight - 0.1f)),
                ref scrollPosition,
                ref viewHeight,
                innerListing =>
                {
                    int count = 0;
                    foreach (VehicleDef def in FilteredDefs)
                    {
                        count++;
                        try
                        {
                            string description = $"{def.description}\n\n{"MP_Source".Translate()} {def.modContentPack?.Name}";
                            RenderRectUtility.DrawItemRow(
                                innerListing,
                                def.uiIcon,
                                def.label ?? def.defName,
                                description,
                                () => VehicleManager.curVehicleDef = def,
                                VehicleManager.curVehicleDef == def);
                        }
                        catch (Exception e)
                        {
                            MP_Log.Error("Error while drawing vehicle list row", e, def);
                        }
                    }

                    if (count == 0)
                    {
                        innerListing.Label("MP_NoVehicles".Translate());
                    }
                });

            listing.End();
        }
    }
}
